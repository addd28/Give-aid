import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/feed.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

void main() {
  testWidgets(
    'News filters by published kind and opens the public opening ID',
    (tester) async {
      tester.view.physicalSize = const Size(320, 640);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      const article = {
        'id': 12,
        'kind': 'Article',
        'publicPath': '/posts/12',
        'content': {
          'title': 'Community report',
          'summary': 'Updates from the programme.',
          'bodyHtml': '<p>Here is the full report.</p>',
        },
      };
      const openingPost = {
        'id': 15,
        'openingId': 42,
        'kind': 'VolunteerOpening',
        'publicPath': '/volunteers/42',
        'canApply': true,
        'content': {
          'title': 'Volunteer mentor',
          'summary': 'Help with the reading group.',
        },
      };
      final requests = <Uri>[];
      final api = GiveAidApi(
        client: MockClient((request) async {
          final uri = request.url;
          requests.add(uri);
          final body = switch (uri.path) {
            '/api/posts' => {
              'items': uri.queryParameters['kind'] == 'VolunteerOpening'
                  ? [openingPost]
                  : [article, openingPost],
              'totalCount': uri.queryParameters['kind'] == 'VolunteerOpening'
                  ? 1
                  : 2,
            },
            '/api/posts/12' => article,
            '/api/volunteer-opportunities/42' => {
              'id': 42,
              'title': 'Volunteer mentor',
              'description': 'Help with the reading group.',
              'canApply': true,
            },
            '/api/posts/opening/42' => openingPost,
            _ => throw ArgumentError('Unexpected request $uri'),
          };
          return http.Response(
            jsonEncode(body),
            200,
            headers: {'content-type': 'application/json'},
          );
        }),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: Scaffold(body: NewsFeed(api: api)),
        ),
      );
      await tester.pumpAndSettle();
      await tester.tap(find.text('Community report'));
      await tester.pumpAndSettle();
      expect(
        find.text('Here is the full report.', findRichText: true),
        findsOne,
      );
      expect(requests.map((uri) => uri.path), contains('/api/posts/12'));

      await tester.pageBack();
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'mentor');
      await tester.testTextInput.receiveAction(TextInputAction.search);
      await tester.pumpAndSettle();
      final openings = find.widgetWithText(ChoiceChip, 'Volunteer openings');
      expect(openings.hitTestable(), findsOneWidget);
      await tester.tap(openings);
      await tester.pumpAndSettle();
      expect(
        requests.last.queryParameters,
        containsPair('kind', 'VolunteerOpening'),
      );
      expect(requests.last.queryParameters['search'], 'mentor');
      expect(find.text('Community report'), findsNothing);
      await tester.tap(find.text('View opening'));
      await tester.pumpAndSettle();
      expect(find.text('Apply now'), findsOne);
      expect(
        requests.map((uri) => uri.path),
        contains('/api/volunteer-opportunities/42'),
      );
    },
  );
}
