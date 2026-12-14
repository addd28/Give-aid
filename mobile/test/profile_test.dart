import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/profile.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

Json profile({String name = 'Jamie Lee', String version = 'v2'}) => {
  'id': 7,
  'fullName': name,
  'email': 'jamie@example.test',
  'phone': '',
  'occupation': '',
  'organizationName': '',
  'role': 'User',
  'isActive': true,
  'createdAtUtc': '2026-11-05T00:00:00Z',
  'rowVersion': version,
};
http.Response json(Json body, {int status = 200}) => http.Response(
  jsonEncode(body),
  status,
  headers: {'content-type': 'application/json'},
);
http.Response login() => json({
  'accessToken': 'test-member-token',
  'expiresAtUtc': '2099-12-31T00:00:00Z',
  'user': profile(name: 'Old Name', version: 'v1'),
});
Finder field(String name) => find.descendant(
  of: find.byKey(ValueKey('profile-$name')),
  matching: find.byType(TextFormField),
);
Future<void> signIn(GiveAidApi api) => api.authenticate({
  'email': 'jamie@example.test',
  'password': 'test-only',
}, register: false);

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  setUp(() => FlutterSecureStorage.setMockInitialValues({}));

  test('Avatar initials preserve Unicode name characters', () {
    expect(profileInitials('Nguyễn Minh Anh'), 'NA');
    expect(profileInitials('  Jamie  '), 'J');
    expect(profileInitials(''), '?');
    expect(profileInitials('👩‍💻 Lan'), '👩‍💻L');
  });

  testWidgets(
    'Profile reads current server data and shows a usable narrow layout',
    (tester) async {
      tester.view.physicalSize = const Size(320, 640);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final requests = <http.Request>[];
      final api = GiveAidApi(
        client: MockClient((request) async {
          requests.add(request);
          return request.url.path == '/api/auth/login'
              ? login()
              : json(profile());
        }),
      );
      addTearDown(api.dispose);
      await signIn(api);
      await tester.pumpWidget(
        MaterialApp(
          builder: (context, child) => MediaQuery(
            data: MediaQuery.of(context)
                .copyWith(textScaler: const TextScaler.linear(1.3)),
            child: child!,
          ),
          home: ProfilePage(api: api),
        ),
      );
      await tester.pumpAndSettle();
      expect(find.text('Jamie Lee'), findsWidgets);
      expect(find.text('Old Name'), findsNothing);
      expect(find.text('Member since Nov 5, 2026'), findsOneWidget);
      expect(find.text('Active'), findsOneWidget);
      expect(api.user.str('rowVersion'), 'v2');
      expect(
        requests.last.headers['Authorization'],
        'Bearer test-member-token',
      );
      expect(find.text('Save Changes').hitTestable(), findsOneWidget);
      expect(
        tester
            .widget<FilledButton>(
              find.widgetWithText(FilledButton, 'Save Changes'),
            )
            .onPressed,
        isNull,
      );
      await tester.ensureVisible(field('organization'));
      expect(find.text('Work & Organization'), findsOneWidget);
      expect(tester.takeException(), isNull);
    },
  );

  testWidgets(
    'Required name and phone validation block invalid profile requests',
    (tester) async {
      final writes = <http.Request>[];
      final api = GiveAidApi(
        client: MockClient((request) async {
          if (request.method == 'PUT') writes.add(request);
          return request.url.path == '/api/auth/login'
              ? login()
              : json(profile());
        }),
      );
      addTearDown(api.dispose);
      await signIn(api);
      await tester.pumpWidget(MaterialApp(home: ProfilePage(api: api)));
      await tester.pumpAndSettle();
      await tester.enterText(field('name'), '   ');
      await tester.pump();
      await tester.tap(find.text('Save Changes'));
      await tester.pumpAndSettle();
      expect(find.text('Please enter your full name.'), findsOneWidget);
      expect(writes, isEmpty);
      await tester.enterText(field('name'), 'New Name');
      await tester.ensureVisible(field('phone'));
      await tester.enterText(field('phone'), 'call me');
      await tester.pump();
      await tester.tap(find.text('Save Changes'));
      await tester.pumpAndSettle();
      expect(find.text('Enter a valid phone number.'), findsOneWidget);
      expect(writes, isEmpty);
    },
  );

  testWidgets(
    'Saving trims fields, updates session and uses the new version on the next save',
    (tester) async {
      final writes = <Json>[];
      var stored = profile();
      final api = GiveAidApi(
        client: MockClient((request) async {
          if (request.url.path == '/api/auth/login') return login();
          if (request.method == 'PUT') {
            final body = jsonDecode(request.body) as Json;
            writes.add(body);
            stored = {
              ...stored,
              ...body,
              'rowVersion': 'v${writes.length + 2}',
            };
          }
          return json(stored);
        }),
      );
      addTearDown(api.dispose);
      await signIn(api);
      await tester.pumpWidget(MaterialApp(home: ProfilePage(api: api)));
      await tester.pumpAndSettle();
      await tester.enterText(field('name'), '  Nguyễn Minh Anh  ');
      await tester.ensureVisible(field('phone'));
      await tester.enterText(field('phone'), '+1 (202) 555-0123');
      await tester.pump();
      await tester.tap(find.text('Save Changes'));
      await tester.pumpAndSettle();
      expect(writes.single, {
        'fullName': 'Nguyễn Minh Anh',
        'phone': '+1 (202) 555-0123',
        'occupation': '',
        'organizationName': '',
        'rowVersion': 'v2',
      });
      expect(find.text('Profile saved.'), findsOneWidget);
      expect(api.user.str('fullName'), 'Nguyễn Minh Anh');
      expect(api.user.str('rowVersion'), 'v3');
      await tester.ensureVisible(field('name'));
      await tester.enterText(field('name'), 'Jamie Updated');
      await tester.pump();
      await tester.tap(find.text('Save Changes'));
      await tester.pumpAndSettle();
      expect(writes.last['rowVersion'], 'v3');
      expect(api.user.str('rowVersion'), 'v4');
    },
  );

  testWidgets('Conflict keeps edits until the user chooses to reload', (
    tester,
  ) async {
    var reads = 0;
    final api = GiveAidApi(
      client: MockClient((request) async {
        if (request.url.path == '/api/auth/login') return login();
        if (request.method == 'PUT') {
          return json({'detail': 'The record was changed.'}, status: 409);
        }
        reads++;
        return json(
          profile(
            name: reads == 1 ? 'Jamie Lee' : 'Jamie Latest',
            version: reads == 1 ? 'v2' : 'v9',
          ),
        );
      }),
    );
    addTearDown(api.dispose);
    await signIn(api);
    await tester.pumpWidget(MaterialApp(home: ProfilePage(api: api)));
    await tester.pumpAndSettle();
    await tester.enterText(field('name'), 'My draft');
    await tester.pump();
    await tester.tap(find.text('Save Changes'));
    await tester.pumpAndSettle();
    expect(
      find.text(
        'Your profile changed on another device. Reload to review the latest details before saving.',
      ),
      findsOneWidget,
    );
    expect(
      tester.widget<TextFormField>(field('name')).controller!.text,
      'My draft',
    );
    await tester.tap(find.widgetWithText(TextButton, 'Reload Profile'));
    await tester.pumpAndSettle();
    expect(find.text('Reload profile?'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Reload'));
    await tester.pumpAndSettle();
    expect(api.user.str('rowVersion'), 'v9');
    expect(
      tester.widget<TextFormField>(field('name')).controller!.text,
      'Jamie Latest',
    );
  });

  testWidgets('Leaving a dirty profile asks before discarding edits', (
    tester,
  ) async {
    final api = GiveAidApi(
      client: MockClient(
        (request) async =>
            request.url.path == '/api/auth/login' ? login() : json(profile()),
      ),
    );
    addTearDown(api.dispose);
    await signIn(api);
    await tester.pumpWidget(
      MaterialApp(
        home: Builder(
          builder: (context) => Scaffold(
            body: TextButton(
              onPressed: () => Navigator.push(
                context,
                MaterialPageRoute<void>(builder: (_) => ProfilePage(api: api)),
              ),
              child: const Text('Open profile'),
            ),
          ),
        ),
      ),
    );
    await tester.tap(find.text('Open profile'));
    await tester.pumpAndSettle();
    await tester.enterText(field('name'), 'Unsaved Name');
    await tester.pump();
    await tester.pageBack();
    await tester.pumpAndSettle();
    expect(find.text('Discard changes?'), findsOneWidget);
    await tester.tap(find.text('Keep editing'));
    await tester.pumpAndSettle();
    expect(
      tester.widget<TextFormField>(field('name')).controller!.text,
      'Unsaved Name',
    );
    await tester.pageBack();
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Discard'));
    await tester.pumpAndSettle();
    expect(find.text('Open profile'), findsOneWidget);
    expect(find.text('My Profile'), findsNothing);
  });
}
