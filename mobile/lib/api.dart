import 'dart:convert';

import 'package:file_selector/file_selector.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:http/http.dart' as http;
import 'package:http_parser/http_parser.dart';

typedef Json = Map<String, dynamic>;

extension JsonFields on Json {
  String str(String key, [String fallback = '']) =>
      this[key]?.toString() ?? fallback;
  bool flag(String key) => this[key] == true;
  Json object(String key) => this[key] is Json ? this[key] as Json : {};
  List<Json> rows(String key) =>
      (this[key] is List ? this[key] as List : const [])
          .whereType<Json>()
          .toList();
}

class ApiFailure implements Exception {
  const ApiFailure(this.message, [this.status]);
  final String message;
  final int? status;
  @override
  String toString() => message;
}

final class GiveAidApi extends ChangeNotifier {
  GiveAidApi({
    http.Client? client,
    Uri? base,
    Uri? website,
    FlutterSecureStorage? storage,
  }) : _client = client ?? http.Client(),
       base =
           base ??
           Uri.parse(
             const String.fromEnvironment(
               'GIVEAID_API_URL',
               defaultValue: 'http://localhost:5080',
             ),
           ),
       website =
           website ??
           Uri.parse(
             const String.fromEnvironment(
               'GIVEAID_WEB_URL',
               defaultValue: 'http://localhost:5173',
             ),
           ),
       _storage = storage ?? const FlutterSecureStorage();

  final http.Client _client;
  final FlutterSecureStorage _storage;
  final Uri base;
  final Uri website;
  Json? _session;
  DateTime? _expiry;
  bool _disposed = false;
  bool ready = false;
  bool get signedIn =>
      _session != null && _expiry?.isAfter(DateTime.now()) == true;
  Json get user => signedIn ? _session!.object('user') : {};
  String get _scope => 'giveaid.${base.origin}';
  bool get _persist => !kIsWeb;
  final Map<String, String> _guestAccess = {};
  String? _latestGuest;

  Future<void> load() async {
    try {
      if (_persist) {
        final raw = await _storage.read(key: '$_scope.session');
        if (raw != null) {
          final session = jsonDecode(raw) as Json;
          _expiry = DateTime.tryParse(session.str('expiresAtUtc'));
          if (_expiry?.isAfter(DateTime.now()) == true) _session = session;
        }
      }
    } catch (_) {
      // A device storage failure still allows a session in memory.
    } finally {
      ready = true;
      if (!_disposed) notifyListeners();
    }
  }

  Uri apiUri(String path, [Map<String, String>? query]) =>
      base.resolve(path).replace(queryParameters: query);

  Map<String, String> _headers({
    bool member = false,
    String? guest,
    bool json = false,
  }) {
    if (member && !signedIn) {
      throw const ApiFailure('Please sign in to continue.', 401);
    }
    return {
      'Accept': 'application/json',
      'Accept-Language': 'en-US',
      if (json) 'Content-Type': 'application/json',
      if (member) 'Authorization': 'Bearer ${_session!.str('accessToken')}',
      'X-Donation-Access': ?guest,
    };
  }

  Future<dynamic> _decode(
    Future<http.Response> response, {
    bool member = false,
  }) async {
    final result = await response.timeout(
      const Duration(seconds: 55),
      onTimeout: () {
        throw const ApiFailure(
          'The server took too long to respond. Try again.',
        );
      },
    );
    dynamic data;
    if (result.bodyBytes.isNotEmpty) {
      try {
        data = jsonDecode(utf8.decode(result.bodyBytes));
      } on FormatException {
        if (result.statusCode >= 200 && result.statusCode < 300) {
          throw const ApiFailure('The server returned an unreadable response.');
        }
      }
    }
    if (result.statusCode >= 200 && result.statusCode < 300) return data;
    if (member && result.statusCode == 401) await signOut();
    final problem = data is Json ? data : <String, dynamic>{};
    final errors = problem
        .object('errors')
        .values
        .expand((value) => value is List ? value : [value]);
    final message = errors.isEmpty
        ? problem.str(
            'detail',
            problem.str('title', 'Request failed (${result.statusCode}).'),
          )
        : errors.join('\n');
    throw ApiFailure(message, result.statusCode);
  }

  Future<dynamic> request(
    String path, {
    Map<String, String>? query,
    String method = 'GET',
    Json? body,
    bool member = false,
    String? guest,
    Map<String, String> extra = const {},
  }) async {
    final req = http.Request(method, apiUri(path, query))
      ..followRedirects = false;
    req.headers.addAll({
      ..._headers(member: member, guest: guest, json: body != null),
      ...extra,
    });
    if (body != null) req.body = jsonEncode(body);
    try {
      return await _decode(
        _client.send(req).then(http.Response.fromStream),
        member: member,
      );
    } on http.ClientException {
      throw const ApiFailure(
        'Could not connect to GIVE-AID. Check your connection and try again.',
      );
    }
  }

  Future<Json> get(
    String path, {
    Map<String, String>? query,
    bool member = false,
    String? guest,
  }) async =>
      (await request(path, query: query, member: member, guest: guest)) as Json;

  Future<void> authenticate(Json fields, {required bool register}) async {
    final session = (await request(
      '/api/auth/${register ? 'register' : 'login'}',
      method: 'POST',
      body: fields,
    )) as Json;
    _session = session;
    _expiry = DateTime.tryParse(session.str('expiresAtUtc'));
    if (!_disposed) notifyListeners();
    await _write('session', jsonEncode(session));
  }

  Future<void> updateProfile(Json fields) async {
    final session = _session;
    final data = await request(
      '/api/auth/me',
      member: true,
      method: 'PUT',
      body: fields,
    );
    if (!identical(session, _session) || session == null) return;
    _session = {...session, 'user': data};
    if (!_disposed) notifyListeners();
    await _write('session', jsonEncode(_session));
  }

  Future<Json> refreshProfile() async {
    final session = _session;
    final profile = await get('/api/auth/me', member: true);
    if (session == null || !identical(session, _session)) {
      throw const ApiFailure(
        'Your session has changed. Please reopen your profile.',
      );
    }
    _session = {...session, 'user': profile};
    if (!_disposed) notifyListeners();
    await _write('session', jsonEncode(_session));
    return profile;
  }

  Future<void> signOut() async {
    _session = null;
    _expiry = null;
    if (!_disposed) notifyListeners();
    if (_persist) {
      try {
        await _storage.delete(key: '$_scope.session');
      } catch (_) {}
    }
  }

  Future<Json> apply(String id, Json fields, XFile cv) async {
    final size = await cv.length();
    if (size == 0 ||
        size > 5 * 1024 * 1024 ||
        !cv.name.toLowerCase().endsWith('.pdf')) {
      throw const ApiFailure('Choose a PDF CV of up to 5 MB.');
    }
    final bytes = await cv.readAsBytes();
    final req =
        http.MultipartRequest(
            'POST',
            apiUri('/api/volunteer-opportunities/$id/applications'),
          )
          ..followRedirects = false
          ..headers.addAll(_headers(member: true))
          ..fields.addAll(
            fields.map((key, value) => MapEntry(key, value.toString())),
          )
          ..files.add(
            http.MultipartFile.fromBytes(
              'cv',
              bytes,
              filename: cv.name,
              contentType: MediaType('application', 'pdf'),
            ),
          );
    return (await _decode(
      _client.send(req).then(http.Response.fromStream),
      member: true,
    )) as Json;
  }

  Future<void> rememberGuest(String id, String access) async {
    _guestAccess[id] = access;
    _latestGuest = id;
    await _write('donation.$id', access);
    await _write('latestDonation', id);
  }

  Future<({XFile file, String name})> applicationCv(String id) async {
    if (!RegExp(r'^[1-9]\d*$').hasMatch(id)) {
      throw const ApiFailure('Invalid application.');
    }
    final req = http.Request('GET', apiUri('/api/applications/$id/cv'))
      ..followRedirects = false
      ..headers.addAll({
        ..._headers(member: true),
        'Accept': 'application/pdf',
      });
    try {
      final result = await _client
          .send(req)
          .then(http.Response.fromStream)
          .timeout(
            const Duration(seconds: 55),
            onTimeout: () {
              throw const ApiFailure(
                'The server took too long to respond. Try again.',
              );
            },
          );
      if (result.statusCode < 200 || result.statusCode >= 300) {
        await _decode(Future.value(result), member: true);
      }
      if (result.headers['content-type']?.split(';').first.trim() !=
              'application/pdf' ||
          result.bodyBytes.isEmpty ||
          result.bodyBytes.length > 5 * 1024 * 1024) {
        throw const ApiFailure('The CV could not be opened.');
      }
      // Native XFile.fromData ignores name; keep it separate for the share sheet.
      return (
        file: XFile.fromData(result.bodyBytes, mimeType: 'application/pdf'),
        name: 'Give-AID-application-$id.pdf',
      );
    } on http.ClientException {
      throw const ApiFailure(
        'Could not load your CV. Check your connection and try again.',
      );
    }
  }

  Future<String?> latestGuestId() async =>
      _latestGuest ?? await _read('latestDonation');

  Future<String?> guestToken(String id) async =>
      _guestAccess[id] ?? await _read('donation.$id');

  Future<String?> _read(String key) async {
    if (!_persist) return null;
    try {
      return await _storage.read(key: '$_scope.$key');
    } catch (_) {
      return null;
    }
  }

  Future<void> _write(String key, String value) async {
    if (!_persist) return;
    try {
      await _storage.write(key: '$_scope.$key', value: value);
    } catch (_) {
      // The current session and guest links remain available in memory.
    }
  }

  @override
  void dispose() {
    _disposed = true;
    _client.close();
    super.dispose();
  }
}
