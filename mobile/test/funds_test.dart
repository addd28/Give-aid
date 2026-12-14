import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/funds.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

void main() {
  testWidgets(
    'Campaign report requests its scope and shows the exact empty state',
    (tester) async {
      final requests = <http.Request>[];
      final api = GiveAidApi(
        client: MockClient((request) async {
          requests.add(request);
          return http.Response(
            jsonEncode({
              'currency': 'USD',
              'received': '1250.00',
              'spent': '25.00',
              'remaining': '1225.00',
              'fees': null,
              'timeline': [],
            }),
            200,
          );
        }),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: FundsPage(api: api, programmeId: '16'),
        ),
      );
      await tester.pumpAndSettle();
      expect(requests.single.url.queryParameters, {'programmeId': '16'});
      expect(requests.single.headers['Accept-Language'], 'en-US');
      expect(find.text(r'$1,250.00'), findsOneWidget);
      await tester.scrollUntilVisible(
        find.text('No published activity yet'),
        150,
      );
      expect(find.text('No published activity yet'), findsOneWidget);
      await tester.ensureVisible(find.text('Financial details'));
      await tester.tap(find.text('Financial details'));
      await tester.pumpAndSettle();
      await tester.ensureVisible(find.text('Pending confirmation'));
      expect(find.text('Pending confirmation'), findsOneWidget);
    },
  );

  testWidgets(
    'Timeline is newest first, with outcome photos and public expense receipts only',
    (tester) async {
      tester.view.physicalSize = const Size(390, 1800);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final api = GiveAidApi();
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: Scaffold(
            body: FundReportContent(
              api: api,
              report: {
                'currency': 'USD',
                'received': '1250.00',
                'spent': '25.00',
                'remaining': '1225.00',
                'timeline': [
                  {
                    'id': 1,
                    'kind': 'Expense',
                    'title': 'Older expense',
                    'amount': '25.00',
                    'currency': 'USD',
                    'occurredAtUtc': '2026-11-28T12:00:00Z',
                    'hasDocument': true,
                  },
                  {
                    'id': 2,
                    'kind': 'Transfer',
                    'title': 'Financial transfer',
                    'occurredAtUtc': '2026-11-30T12:00:00Z',
                  },
                  {
                    'id': -29,
                    'kind': 'CampaignUpdate',
                    'title': 'School supplies delivered',
                    'amount': '0.00',
                    'currency': 'USD',
                    'occurredAtUtc': '2026-11-29T12:00:00Z',
                    'hasDocument': true,
                    'detailsUrl': '/programmes/school/updates/29',
                    'photos': [
                      {
                        'imageUrl': '/uploads/outcome.png',
                        'caption': 'Students received their supplies.',
                      },
                    ],
                  },
                ],
              },
            ),
          ),
        ),
      );
      await tester.pumpAndSettle();
      expect(find.text('Financial transfer'), findsNothing);
      expect(
        tester.getTopLeft(find.text('School supplies delivered')).dy,
        lessThan(tester.getTopLeft(find.text('Older expense')).dy),
      );
      expect(find.text('Outcome'), findsOneWidget);
      expect(find.text('Expense'), findsOneWidget);
      expect(find.text('Students received their supplies.'), findsOneWidget);
      expect(find.byType(Image), findsOneWidget);
      expect(find.text('Read details'), findsOneWidget);
      expect(find.text('View receipt'), findsOneWidget);
      expect(find.text(r'$0.00'), findsNothing);
      expect(tester.takeException(), isNull);
    },
  );
}
