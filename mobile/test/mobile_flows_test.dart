import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/discover.dart';
import 'package:giveaid_mobile/donations.dart';
import 'package:giveaid_mobile/main.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

http.Response json(Json body) => http.Response(
  jsonEncode(body),
  200,
  headers: {'content-type': 'application/json'},
);

Json page([List<Json> items = const []]) => {
  'items': items,
  'totalCount': items.length,
};

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  testWidgets(
    'A guest can read a published opening and return to apply after signing in',
    (tester) async {
      FlutterSecureStorage.setMockInitialValues({});
      tester.view.physicalSize = const Size(390, 840);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final requests = <http.Request>[];
      final opening = <String, dynamic>{
        'id': 42,
        'title': 'Reading Club Mentor',
        'location': 'Da Nang',
        'deadlineUtc': '2099-12-31T12:00:00Z',
        'canApply': true,
        'description': 'Read with children.',
        'requirements': 'Weekly availability.',
      };
      final api = GiveAidApi(
        client: MockClient((request) async {
          requests.add(request);
          return switch (request.url.path) {
            '/api/volunteer-opportunities' => json(page([opening])),
            '/api/volunteer-opportunities/42' => json(opening),
            '/api/posts/opening/42' => json({
              'content': {
                'title': 'Reading Club Mentor',
                'bodyHtml': '<p>Host small reading groups.</p>',
              },
            }),
            '/api/auth/login' => json({
              'accessToken': 'test-only',
              'expiresAtUtc': '2099-12-31T12:00:00Z',
              'user': {'fullName': 'Jamie Lee', 'email': 'jamie@example.test'},
            }),
            _ => json(page()),
          };
        }),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(GiveAidApp(api: api));
      await tester.pumpAndSettle();
      await tester.tap(
        find.widgetWithText(OutlinedButton, 'Volunteer openings'),
      );
      await tester.pumpAndSettle();
      await tester.tap(find.text('Reading Club Mentor'));
      await tester.pumpAndSettle();
      expect(
        find.text('Host small reading groups.', findRichText: true),
        findsOneWidget,
      );
      expect(
        requests
            .where((r) => r.url.path.contains('42'))
            .every((r) => r.headers['Authorization'] == null),
        isTrue,
      );

      await tester.scrollUntilVisible(
        find.text('Apply now'),
        120,
        scrollable: find.byType(Scrollable).last,
      );
      await tester.tap(find.text('Apply now'));
      await tester.pumpAndSettle();
      await tester.enterText(
        find.byType(TextFormField).at(0),
        'jamie@example.test',
      );
      await tester.enterText(
        find.byType(TextFormField).at(1),
        'password-example',
      );
      await tester.tap(find.widgetWithText(FilledButton, 'Sign in'));
      await tester.pumpAndSettle();
      expect(find.text('Apply to volunteer'), findsOneWidget);
      expect(find.widgetWithText(TextFormField, 'Jamie Lee'), findsOneWidget);
      expect(find.text('Choose CV (PDF, up to 5 MB)'), findsOneWidget);
      expect(
        requests.singleWhere((r) => r.url.path == '/api/auth/login').method,
        'POST',
      );
    },
  );

  testWidgets(
    'Guest donation uses the checkout scope and reads the outcome with its private capability',
    (tester) async {
      FlutterSecureStorage.setMockInitialValues({});
      tester.view.physicalSize = const Size(390, 840);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final requests = <http.Request>[];
      final api = GiveAidApi(
        client: MockClient((request) async {
          requests.add(request);
          return switch (request.url.path) {
            '/api/checkout' => json({
              'targetName': 'Support GIVE-AID',
              'recipientName': 'GIVE-AID',
              'canPay': true,
            }),
            '/api/guest-donations/checkout' => json({
              'checkoutToken': 'test-scope',
            }),
            '/api/guest-donations' => json({
              'id': '9007199254740993',
              'guestAccessToken': 'test-capability',
            }),
            '/api/guest-donations/9007199254740993' => json({
              'donation': {
                'targetName': 'Support GIVE-AID',
                'donationCode': 'TEST-01',
                'amount': '10.00',
                'currency': 'USD',
                'status': 'Pending',
                'canPay': true,
              },
              'payments': [],
            }),
            _ => json(page()),
          };
        }),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(GiveAidApp(api: api));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Donate to Give-AID'));
      await tester.pumpAndSettle();
      final submit = find.text('Continue to payment');
      expect(submit.hitTestable(), findsOneWidget);
      await tester.tap(submit);
      await tester.pumpAndSettle();
      expect(find.text('Enter Donor name.').hitTestable(), findsOneWidget);
      expect(requests.where((r) => r.method == 'POST'), isEmpty);

      final quickAmount = find.widgetWithText(ChoiceChip, r'$25.00');
      await tester.ensureVisible(quickAmount);
      await tester.tap(quickAmount);
      await tester.pumpAndSettle();
      expect(tester.widget<ChoiceChip>(quickAmount).selected, isTrue);
      expect(find.text(r'Total · $25.00 USD'), findsOneWidget);
      await tester.enterText(find.byType(TextFormField).first, '18,50');
      await tester.pump();
      expect(find.text(r'Total · $18.50 USD'), findsOneWidget);
      await tester.enterText(find.byType(TextFormField).at(1), 'Jamie Lee');
      await tester.enterText(
        find.byType(TextFormField).at(2),
        'jamie@example.test',
      );
      await tester.tap(submit);
      await tester.pumpAndSettle();
      expect(find.text('Open PayPal Sandbox'), findsOneWidget);
      final create = requests.singleWhere(
        (r) => r.url.path == '/api/guest-donations',
      );
      final body = jsonDecode(create.body) as Json;
      expect(body['amount'], '18.50');
      expect(body['isGiveAidSupport'], true);
      expect(create.headers['X-Guest-Checkout'], 'test-scope');
      final detail = requests.singleWhere(
        (r) => r.url.path.endsWith('/9007199254740993'),
      );
      expect(detail.headers['X-Donation-Access'], 'test-capability');
      expect(detail.url.query, isEmpty);
    },
  );

  testWidgets('A closed campaign can send an explicit USD Sandbox test', (
    tester,
  ) async {
    FlutterSecureStorage.setMockInitialValues({});
    tester.view.physicalSize = const Size(320, 640);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);
    addTearDown(tester.view.resetViewInsets);
    final requests = <http.Request>[];
    final api = GiveAidApi(
      client: MockClient((request) async {
        requests.add(request);
        return switch (request.url.path) {
          '/api/programmes/archive' => json({
            'id': 42,
            'slug': 'archive',
            'title': 'Archive campaign',
            'status': 'Completed',
            'acceptsDonations': false,
            'currency': 'VND',
            'raisedAmount': '120000.00',
            'description': List.filled(
              16,
              'Read about the project.',
            ).join('\n\n'),
          }),
          '/api/checkout' => json({
            'targetName': 'Archive campaign',
            'recipientName': 'Sandbox merchant',
            'canPay': true,
            'isCampaignSandboxTest': true,
          }),
          '/api/guest-donations/checkout' => json({
            'checkoutToken': 'test-scope',
          }),
          '/api/guest-donations' => json({
            'id': '1042',
            'guestAccessToken': 'test-capability',
          }),
          '/api/guest-donations/1042' => json({
            'donation': {
              'targetName': 'Archive campaign',
              'amount': '10.00',
              'currency': 'USD',
              'status': 'Pending',
              'canPay': true,
              'isCampaignSandboxTest': true,
            },
            'payments': [],
          }),
          _ => json(page()),
        };
      }),
    );
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        builder: (context, child) => MediaQuery(
          data: MediaQuery.of(context)
              .copyWith(textScaler: const TextScaler.linear(1.3)),
          child: child!,
        ),
        home: CampaignDetail(api: api, slug: 'archive'),
      ),
    );
    await tester.pumpAndSettle();
    final donate = find.widgetWithText(FilledButton, 'Donate to This Campaign');
    final position = tester.getCenter(donate);
    await tester.drag(find.byType(ListView), const Offset(0, -500));
    await tester.pumpAndSettle();
    expect(donate.hitTestable(), findsOneWidget);
    expect(tester.getCenter(donate), position);
    await tester.tap(donate);
    await tester.pumpAndSettle();
    expect(
      find.text(
        'This payment uses USD test funds. Campaign fundraising totals are reported separately.',
      ),
      findsOneWidget,
    );
    final amountField = find.byType(TextFormField).first;
    await tester.ensureVisible(amountField);
    await tester.pumpAndSettle();
    expect(amountField.hitTestable(), findsOneWidget);
    await tester.tap(amountField);
    await tester.pump();
    tester.view.viewInsets = const FakeViewPadding(bottom: 280);
    await tester.pumpAndSettle();
    expect(tester.testTextInput.isVisible, isTrue);
    expect(tester.takeException(), isNull);
    tester.view.resetViewInsets();
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextFormField).at(1), 'Sandbox tester');
    await tester.enterText(
      find.byType(TextFormField).at(2),
      'tester@example.invalid',
    );
    await tester.tap(find.text('Continue to payment'));
    await tester.pumpAndSettle();
    expect(find.text('Open PayPal Sandbox'), findsOneWidget);
    final payload = jsonDecode(
      requests.singleWhere((r) => r.url.path == '/api/guest-donations').body,
    ) as Json;
    expect(payload['programmeId'], 42);
    expect(payload['currency'], 'USD');
    expect(payload['isCampaignSandboxTest'], true);
  });

  testWidgets(
    'Check payment remains available until the server confirms payment',
    (tester) async {
      tester.view.physicalSize = const Size(320, 640);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final checks = <http.Request>[];
      final api = GiveAidApi(
        client: MockClient((request) async {
          if (request.url.path == '/api/paypal/donations/42/capture') {
            checks.add(request);
            return json({
              if (checks.length == 1) 'issue': 'Awaiting PayPal approval.',
            });
          }
          expect(request.url.path, '/api/guest-donations/42');
          final paid = checks.length == 2;
          return json({
            'donation': {
              'targetName': 'Archive campaign',
              'amount': '25.00',
              'currency': 'USD',
              'status': paid ? 'Paid' : 'Pending',
              'hasOpenAttempt': !paid,
              'programmeId': 7,
              'isCampaignSandboxTest': true,
            },
            'payments': [
              {'status': paid ? 'Succeeded' : 'Created'},
            ],
          });
        }),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: DonationDetail(api: api, id: '42', guest: 'test-capability'),
        ),
      );
      await tester.pumpAndSettle();
      final check = find.widgetWithText(FilledButton, 'Check payment');
      expect(check.hitTestable(), findsOneWidget);
      expect(
        find.widgetWithText(TextButton, 'Reopen PayPal Sandbox'),
        findsOneWidget,
      );

      await tester.tap(check);
      await tester.pumpAndSettle();
      expect(find.text('Awaiting PayPal approval.'), findsOneWidget);
      expect(find.text('Payment confirmed'), findsNothing);
      expect(check.hitTestable(), findsOneWidget);

      await tester.tap(check);
      await tester.pumpAndSettle();
      expect(find.text('Payment confirmed'), findsOneWidget);
      expect(find.text('View campaign use of funds'), findsOneWidget);
      expect(check, findsNothing);
      expect(checks.map((r) => r.method), ['POST', 'POST']);
      expect(
        checks.every(
          (r) => r.headers['X-Donation-Access'] == 'test-capability',
        ),
        isTrue,
      );
    },
  );
}
