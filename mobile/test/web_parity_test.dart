import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/account.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/campaign_picker.dart';
import 'package:giveaid_mobile/donations.dart';
import 'package:giveaid_mobile/invitations.dart';
import 'package:giveaid_mobile/ui.dart';
import 'package:giveaid_mobile/volunteer.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

http.Response json(Json value) => http.Response(
  jsonEncode(value),
  200,
  headers: {'content-type': 'application/json'},
);

Json campaign({int id = 16}) => {
  'id': id,
  'title': 'School supplies',
  'slug': 'school',
  'status': 'Ongoing',
  'endsAtUtc': '2099-12-31T00:00:00Z',
  'acceptsDonations': true,
  'currency': 'USD',
  'targetAmount': '2000.00',
  'donationOpensAtUtc': '2020-01-01T00:00:00Z',
  'donationClosesAtUtc': '2099-01-01T00:00:00Z',
};

Json session() => {
  'accessToken': 'test-member-token',
  'expiresAtUtc': '2099-12-31T00:00:00Z',
  'user': {'id': 7, 'fullName': 'Jamie', 'email': 'jamie@example.test'},
};

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  setUp(() => FlutterSecureStorage.setMockInitialValues({}));

  test('Donation invitations enforce activity dates, fundraising window, status and USD', () {
    final now = DateTime.utc(2026, 11, 30);
    expect(canInviteCampaign(campaign(), now: now), isTrue);
    for (final changes in [
      {'status': 'Completed'},
      {'status': 'Cancelled'},
      {'acceptsDonations': false},
      {'currency': 'VND'},
      {'targetAmount': '0.00'},
      {'endsAtUtc': now.toIso8601String()},
      {'donationClosesAtUtc': now.toIso8601String()},
      {'donationOpensAtUtc': '2099-01-01T00:00:00Z'},
    ]) {
      expect(
        canInviteCampaign({...campaign(), ...changes}, now: now),
        isFalse,
        reason: '$changes',
      );
    }
    expect(
      canJoinActivity({...campaign(), 'acceptsDonations': false}, now: now),
      isTrue,
    );
  });

  testWidgets('Invitation picker can page past expired legacy choices', (
    tester,
  ) async {
    final requests = <Uri>[];
    final api = GiveAidApi(
      client: MockClient((request) async {
        requests.add(request.url);
        final ongoing = request.url.queryParameters['status'] == 'Ongoing';
        final second = request.url.queryParameters['page'] == '2';
        return json({
          'items': ongoing
              ? []
              : second
              ? [campaign()]
              : [
                  for (var id = 1; id <= 12; id++)
                    {...campaign(id: id), 'endsAtUtc': '2020-01-01T00:00:00Z'},
                ],
          'totalCount': ongoing ? 0 : 13,
        });
      }),
    );
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: EligibleCampaignPicker(
            api: api,
            invitations: true,
            onSelected: (_) async {},
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('School supplies'), findsNothing);
    await tester.tap(find.text('Load more campaigns'));
    await tester.pumpAndSettle();
    expect(find.text('School supplies'), findsOneWidget);
    expect(requests.length, 4);
    expect(
      requests.every(
        (request) => request.queryParameters['acceptsDonations'] == 'true',
      ),
      isTrue,
    );
    expect(
      requests.every(
        (request) =>
            !request.queryParameters.containsKey('includeCampaignSandboxTests'),
      ),
      isTrue,
    );
  });

  testWidgets('Copy invitation rechecks a campaign that closed after loading', (
    tester,
  ) async {
    var calls = 0;
    var copied = false;
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(SystemChannels.platform, (call) async {
          if (call.method == 'Clipboard.setData') copied = true;
          return null;
        });
    addTearDown(
      () => TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
          .setMockMethodCallHandler(SystemChannels.platform, null),
    );
    final api = GiveAidApi(
      client: MockClient((_) async {
        calls++;
        return json({...campaign(), if (calls > 1) 'acceptsDonations': false});
      }),
    );
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: CampaignInvitation(api: api, slug: 'school'),
      ),
    );
    await tester.pumpAndSettle();
    await tester.tap(find.text('Copy campaign link'));
    await tester.pumpAndSettle();
    expect(calls, 2);
    expect(copied, isFalse);
    expect(
      find.text(
        'This campaign is no longer open for donation invitations. Please choose another campaign.',
      ),
      findsOneWidget,
    );
  });

  testWidgets('Activities search and status use member API filters together', (
    tester,
  ) async {
    final requests = <http.Request>[];
    final api = GiveAidApi(
      client: MockClient((request) async {
        requests.add(request);
        if (request.url.path == '/api/auth/login') return json(session());
        return json({'items': [], 'totalCount': 0});
      }),
    );
    addTearDown(api.dispose);
    await api.authenticate({
      'email': 'jamie@example.test',
      'password': 'test-only',
    }, register: false);
    await tester.pumpWidget(MaterialApp(home: ActivitiesPage(api: api)));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'reading club');
    await tester.testTextInput.receiveAction(TextInputAction.search);
    await tester.pumpAndSettle();
    await tester.tap(find.byType(DropdownButtonFormField<String>));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Approved').last);
    await tester.pumpAndSettle();
    expect(requests.last.url.queryParameters, {
      'page': '1',
      'pageSize': '12',
      'status': 'Approved',
      'search': 'reading club',
    });
    expect(requests.last.headers['Authorization'], 'Bearer test-member-token');
    expect(find.byTooltip('Register Your Interest'), findsOneWidget);
  });

  testWidgets(
    'Closed support conversations preserve replies and disable composing',
    (tester) async {
      final api = GiveAidApi(
        client: MockClient((request) async {
          if (request.url.path == '/api/auth/login') return json(session());
          if (request.url.path.endsWith('/replies')) {
            return json({
              'items': [
                {
                  'isAdmin': true,
                  'content': 'We have answered your question.',
                  'createdAtUtc': '2026-11-30T00:00:00Z',
                },
              ],
              'totalCount': 1,
            });
          }
          return json({
            'subject': 'About volunteering',
            'content': 'Tôi muốn tham gia.',
            'status': 'Closed',
          });
        }),
      );
      addTearDown(api.dispose);
      await api.authenticate({
        'email': 'jamie@example.test',
        'password': 'test-only',
      }, register: false);
      await tester.pumpWidget(
        MaterialApp(
          home: QuestionThread(api: api, id: '4'),
        ),
      );
      await tester.pumpAndSettle();
      expect(find.text('Tôi muốn tham gia.'), findsOneWidget);
      expect(find.text('We have answered your question.'), findsOneWidget);
      expect(find.byType(TextFormField), findsNothing);
    },
  );

  test('CV export uses a member header and preserves PDF bytes', () async {
    final requests = <http.Request>[];
    final bytes = utf8.encode('%PDF-1.7\nfictional-test-cv');
    final api = GiveAidApi(
      client: MockClient((request) async {
        requests.add(request);
        return request.url.path == '/api/auth/login'
            ? json(session())
            : http.Response.bytes(
                bytes,
                200,
                headers: {'content-type': 'application/pdf'},
              );
      }),
    );
    addTearDown(api.dispose);
    await expectLater(api.applicationCv('7'), throwsA(isA<ApiFailure>()));
    expect(requests, isEmpty);
    await api.authenticate({
      'email': 'jamie@example.test',
      'password': 'test-only',
    }, register: false);
    final cv = await api.applicationCv('7');
    expect(await cv.file.readAsBytes(), bytes);
    expect(cv.name, 'Give-AID-application-7.pdf');
    expect(requests.last.url.path, '/api/applications/7/cv');
    expect(requests.last.url.query, isEmpty);
    expect(requests.last.headers['Authorization'], 'Bearer test-member-token');
    expect(requests.last.headers['Accept'], 'application/pdf');
  });

  testWidgets(
    'Saved article HTML displays headings, formatting, images and captions',
    (tester) async {
      await tester.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: SingleChildScrollView(
              child: Article(
                base: Uri.parse('http://localhost:5080'),
                html:
                    '<h2>Community impact</h2><p><strong>Thank you</strong> to our volunteers.</p>'
                    '<ul><li>School supplies delivered</li></ul>'
                    '<figure><img src="/uploads/impact.png" alt="School supplies" /><figcaption>Published outcome photo</figcaption></figure>',
              ),
            ),
          ),
        ),
      );
      await tester.pumpAndSettle();
      expect(find.text('Community impact', findRichText: true), findsOneWidget);
      expect(
        find.text('School supplies delivered', findRichText: true),
        findsOneWidget,
      );
      expect(
        find.text('Published outcome photo', findRichText: true),
        findsOneWidget,
      );
      expect(find.byType(Image), findsWidgets);
    },
  );

  testWidgets(
    'Paid donation shows fresh campaign totals and provider references',
    (tester) async {
      final api = GiveAidApi(
        client: MockClient((request) async {
          if (request.url.path == '/api/programmes/school') {
            return json({
              ...campaign(),
              'raisedAmount': '1250.00',
              'successfulDonationCount': 4,
            });
          }
          return json({
            'donation': {
              'status': 'Paid',
              'programmeId': 16,
              'programmeSlug': 'school',
              'targetName': 'School supplies',
              'amount': '25.00',
              'currency': 'USD',
            },
            'payments': [
              {
                'provider': 'PayPalSandbox',
                'status': 'Succeeded',
                'payPalOrderId': 'TEST-ORDER',
                'providerReference': 'TEST-CAPTURE',
              },
            ],
          });
        }),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: DonationDetail(api: api, id: '7', guest: 'test-capability'),
        ),
      );
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Campaign Progress After Payment'),
        180,
      );
      await tester.pumpAndSettle();
      expect(find.text(r'Amount Raised: $1,250.00'), findsOneWidget);
      expect(find.text('4 successful donations'), findsOneWidget);
      expect(find.text('Private link'), findsNothing);
      expect(find.text('Payment Attempts'), findsNothing);
    },
  );
}
