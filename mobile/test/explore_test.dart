import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/explore.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

void main() {
  test(
    'upcoming preview pages past campaigns with stale Upcoming status',
    () async {
      final seenPages = <String>[];
      final now = DateTime.now().toUtc();
      final past = now.subtract(const Duration(days: 5)).toIso8601String();
      final future = now.add(const Duration(days: 5)).toIso8601String();
      final api = GiveAidApi(
        client: MockClient((request) async {
          final query = request.url.queryParameters;
          expect(request.url.path, '/api/programmes');
          expect(query['status'], 'Upcoming');
          expect(query['sort'], 'soonest');
          seenPages.add(query['page']!);
          final rows = query['page'] == '1'
              ? List.generate(12, (i) => {'id': i + 1, 'startsAtUtc': past})
              : [
                  {'id': 13, 'startsAtUtc': past},
                  {'id': 14, 'startsAtUtc': future},
                  {'id': 15, 'startsAtUtc': future},
                ];
          return http.Response(
            jsonEncode({'items': rows, 'totalCount': 15}),
            200,
          );
        }),
      );
      addTearDown(api.dispose);

      final upcoming = await upcomingActivities(api, limit: 1);

      expect(seenPages, ['1', '2']);
      expect(upcoming.map((campaign) => campaign['id']), [14]);
    },
  );
}
