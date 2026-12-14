import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/donation_history.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

void main() {
  testWidgets('History applies server filters and keeps the submitted search', (
    tester,
  ) async {
    final requests = <Uri>[];
    final api = GiveAidApi(
      client: MockClient((request) async {
        requests.add(request.url);
        return http.Response(
          jsonEncode({
            'items': [
              {
                'donorName': 'Jamie',
                'isAnonymous': false,
                'amount': '1250.00',
                'currency': 'USD',
              },
            ],
            'totalCount': 1,
          }),
          200,
        );
      }),
    );
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: CampaignDonations(api: api, path: '/programmes/school'),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text(r'$1,250.00'), findsOneWidget);
    expect(find.text('1 paid contribution'), findsOneWidget);
    await tester.enterText(find.byType(TextField), 'Jamie');
    await tester.testTextInput.receiveAction(TextInputAction.search);
    await tester.pumpAndSettle();
    await tester.tap(find.text('More filters'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextFormField).at(0), '25.00');
    await tester.tap(find.text('Apply filters'));
    await tester.pumpAndSettle();
    expect(requests.last.path, '/api/programmes/school/donations');
    expect(requests.last.queryParameters, {
      'page': '1',
      'search': 'Jamie',
      'minAmount': '25.00',
    });
    expect(find.text('Filters (1)'), findsOneWidget);
  });

  testWidgets('History rejects inverted amounts before calling the server', (
    tester,
  ) async {
    await tester.pumpWidget(
      const MaterialApp(home: DonationFilters(filters: {})),
    );
    await tester.enterText(find.byType(TextFormField).at(0), '50.00');
    await tester.enterText(find.byType(TextFormField).at(1), '25.00');
    await tester.tap(find.text('Apply filters'));
    await tester.pumpAndSettle();
    await tester.ensureVisible(
      find.text('Maximum Amount must not be less than Minimum Amount.'),
    );
    expect(
      find.text('Maximum Amount must not be less than Minimum Amount.'),
      findsOneWidget,
    );
  });
}
