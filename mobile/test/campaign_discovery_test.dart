import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/discover.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

void main() {
  testWidgets('Giving preserves the selected filters until they are cleared', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(390, 840);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final calls = <Uri>[];
    final api = GiveAidApi(
      client: MockClient((request) async {
        calls.add(request.url);
        final items = switch (request.url.path) {
          '/api/causes' => [
            {'id': 7, 'name': 'Education'},
          ],
          '/api/programmes' => [
            {
              'id': 9,
              'slug': 'books-for-schools',
              'title': 'Books for Schools',
              'ngoName': 'School Network',
              'currency': 'USD',
              'raisedAmount': '12.34',
              'targetAmount': '50.00',
              'successfulDonationCount': 2,
            },
          ],
          _ => <Json>[],
        };
        return http.Response(
          jsonEncode({'items': items, 'totalCount': items.length}),
          200,
        );
      }),
    );
    addTearDown(api.dispose);

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(body: GivingPage(api: api)),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text(r'$12.34 raised'), findsWidgets);
    expect(
      calls.any(
        (call) =>
            call.path == '/api/programmes' &&
            call.queryParameters['acceptsDonations'] == 'true' &&
            call.queryParameters['sort'] == 'most-funded',
      ),
      isTrue,
    );
    expect(
      calls.every(
        (call) =>
            !call.queryParameters.containsKey('includeCampaignSandboxTests'),
      ),
      isTrue,
    );

    await tester.ensureVisible(find.widgetWithText(ActionChip, 'Education'));
    await tester.tap(find.widgetWithText(ActionChip, 'Education'));
    await tester.pumpAndSettle();
    expect(find.text('1 campaign'), findsOneWidget);
    await tester.enterText(find.byType(TextField), 'water & books');
    await tester.testTextInput.receiveAction(TextInputAction.search);
    await tester.pumpAndSettle();
    await tester.tap(find.byTooltip('Sort campaigns'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Most raised'));
    await tester.pumpAndSettle();

    expect(calls.last.path, '/api/programmes');
    expect(calls.last.queryParameters, {
      'page': '1',
      'pageSize': '12',
      'causeId': '7',
      'search': 'water & books',
      'sort': 'most-funded',
    });

    await tester.tap(find.byTooltip('Clear search'));
    await tester.pumpAndSettle();
    expect(calls.last.queryParameters['search'], isNull);
    expect(calls.last.queryParameters['causeId'], '7');
    expect(calls.last.queryParameters['sort'], 'most-funded');

    await tester.tap(find.text('Reset filters'));
    await tester.pumpAndSettle();
    expect(calls.last.queryParameters['causeId'], isNull);
    expect(calls.last.queryParameters['sort'], 'newest');
  });
}
