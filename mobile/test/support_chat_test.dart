import 'dart:async';
import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/account.dart';
import 'package:giveaid_mobile/api.dart';
import 'package:giveaid_mobile/support_ui.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';

http.Response json(Json value, {int status = 200}) => http.Response(
  jsonEncode(value),
  status,
  headers: {'content-type': 'application/json'},
);
Json conversation({String status = 'Open', String version = 'AAAAAAAAAAE='}) =>
    {
      'id': 9,
      'subject': 'About volunteering',
      'content': 'Tôi muốn tham gia.',
      'status': status,
      'rowVersion': version,
      'createdAtUtc': '2026-11-30T01:00:00Z',
    };
Json message(int id, {bool team = false}) => {
  'id': id,
  'isAdmin': team,
  'senderName': team ? 'Jamie Support' : 'Member',
  'content': 'Message $id',
  'createdAtUtc': DateTime.utc(2026, 11, 30, 2, id).toIso8601String(),
};

Future<GiveAidApi> memberApi(
  Future<http.Response> Function(http.Request) handle,
) async {
  final api = GiveAidApi(
    client: MockClient((request) async {
      if (request.url.path == '/api/auth/login') {
        return json({
          'accessToken': 'test-member-token',
          'expiresAtUtc': '2099-12-31T00:00:00Z',
          'user': {
            'id': 7,
            'fullName': 'Member',
            'email': 'member@example.test',
          },
        });
      }
      return handle(request);
    }),
  );
  await api.authenticate({
    'email': 'member@example.test',
    'password': 'test-only',
  }, register: false);
  return api;
}

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  setUp(() => FlutterSecureStorage.setMockInitialValues({}));

  testWidgets(
    'New question validates fields and opens the created private conversation',
    (tester) async {
      final writes = <http.Request>[];
      final api = await memberApi((request) async {
        if (request.method == 'POST') {
          writes.add(request);
          return json(conversation());
        }
        return request.url.path.endsWith('/replies')
            ? json({'items': [], 'totalCount': 0})
            : json(conversation());
      });
      addTearDown(api.dispose);
      await tester.pumpWidget(MaterialApp(home: NewQuestion(api: api)));
      await tester.pumpAndSettle();
      expect(find.text('Give-AID Support'), findsOneWidget);
      await tester.tap(find.text('Submit Question'));
      await tester.pumpAndSettle();
      expect(find.text('Please enter a subject.'), findsOneWidget);
      expect(writes, isEmpty);
      await tester.enterText(
        find.byKey(const ValueKey('question-subject')),
        '  About volunteering  ',
      );
      await tester.ensureVisible(
        find.byKey(const ValueKey('question-content')),
      );
      await tester.enterText(
        find.byKey(const ValueKey('question-content')),
        '  Tôi muốn tham gia.  ',
      );
      await tester.pump();
      await tester.tap(find.text('Submit Question'));
      await tester.pumpAndSettle();
      expect(jsonDecode(writes.single.body), {
        'subject': 'About volunteering',
        'content': 'Tôi muốn tham gia.',
      });
      expect(
        writes.single.headers['Authorization'],
        'Bearer test-member-token',
      );
      expect(find.text('Original question'), findsOneWidget);
      expect(find.byKey(const ValueKey('support-reply')), findsOneWidget);
      expect(find.text('Submit Question'), findsNothing);
    },
  );

  testWidgets(
    'Compose keeps a draft after a failed submission and fits a small keyboard viewport',
    (tester) async {
      tester.view.physicalSize = const Size(320, 640);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      addTearDown(tester.view.resetViewInsets);
      final api = await memberApi(
        (_) async => json({'detail': 'Please try again.'}, status: 503),
      );
      addTearDown(api.dispose);
      await tester.pumpWidget(MaterialApp(home: NewQuestion(api: api)));
      await tester.pumpAndSettle();
      await tester.enterText(
        find.byKey(const ValueKey('question-subject')),
        'My subject',
      );
      await tester.ensureVisible(
        find.byKey(const ValueKey('question-content')),
      );
      await tester.enterText(
        find.byKey(const ValueKey('question-content')),
        'My unsent message',
      );
      tester.view.viewInsets = const FakeViewPadding(bottom: 280);
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Submit Question'),
        180,
        scrollable: find.byType(Scrollable).first,
      );
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      await tester.tap(find.text('Submit Question'));
      await tester.pumpAndSettle();
      expect(find.text('Please try again.'), findsOneWidget);
      expect(
        tester
            .widget<TextFormField>(
              find.byKey(const ValueKey('question-content')),
            )
            .controller!
            .text,
        'My unsent message',
      );
    },
  );

  testWidgets('Team and member bubbles appear in chronological order', (
    tester,
  ) async {
    final api = await memberApi(
      (request) async => request.url.path.endsWith('/replies')
          ? json({
              'items': [message(2), message(1, team: true)],
              'totalCount': 2,
            })
          : json(conversation()),
    );
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: QuestionThread(api: api, id: '9'),
      ),
    );
    await tester.pumpAndSettle();
    expect(
      tester.getTopLeft(find.text('Message 1')).dy,
      lessThan(tester.getTopLeft(find.text('Message 2')).dy),
    );
    expect(
      tester.getTopLeft(find.text('Message 1')).dx,
      lessThan(tester.getTopLeft(find.text('Message 2')).dx),
    );
    expect(find.text('Jamie Support'), findsOneWidget);
    expect(find.text('Awaiting Reply'), findsOneWidget);
    expect(find.text('Tôi muốn tham gia.'), findsOneWidget);
  });

  testWidgets(
    'Reply conflict preserves the draft and refresh supplies the next RowVersion',
    (tester) async {
      var version = 'AAAAAAAAAAE=';
      final writes = <Json>[];
      final replies = <Json>[];
      final api = await memberApi((request) async {
        if (request.method == 'POST') {
          final body = jsonDecode(request.body) as Json;
          writes.add(body);
          if (writes.length == 1) {
            return json({'detail': 'Changed elsewhere.'}, status: 409);
          }
          version = 'AAAAAAAAAAM=';
          replies.add({...message(1), 'content': body['content']});
          return json(conversation(version: version));
        }
        return request.url.path.endsWith('/replies')
            ? json({'items': replies, 'totalCount': replies.length})
            : json(conversation(version: version));
      });
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: QuestionThread(api: api, id: '9'),
        ),
      );
      await tester.pumpAndSettle();
      await tester.enterText(
        find.byKey(const ValueKey('support-reply')),
        '  Thank you  ',
      );
      await tester.pump();
      await tester.tap(find.byTooltip('Send Reply'));
      await tester.pumpAndSettle();
      expect(
        find.text(
          'This conversation changed. Refresh to review the latest replies before sending again.',
        ),
        findsOneWidget,
      );
      expect(
        tester
            .widget<TextFormField>(find.byKey(const ValueKey('support-reply')))
            .controller!
            .text,
        '  Thank you  ',
      );
      version = 'AAAAAAAAAAI=';
      await tester.tap(find.byTooltip('Refresh conversation'));
      await tester.pumpAndSettle();
      await tester.tap(find.byTooltip('Send Reply'));
      await tester.pumpAndSettle();
      expect(writes.last, {
        'content': 'Thank you',
        'rowVersion': 'AAAAAAAAAAI=',
      });
      expect(find.text('Thank you'), findsOneWidget);
      expect(
        tester
            .widget<TextFormField>(find.byKey(const ValueKey('support-reply')))
            .controller!
            .text,
        isEmpty,
      );
    },
  );

  testWidgets('A pending send cannot create a second reply', (tester) async {
    final pending = Completer<http.Response>();
    var writes = 0;
    final api = await memberApi((request) async {
      if (request.method == 'POST') {
        writes++;
        return pending.future;
      }
      return request.url.path.endsWith('/replies')
          ? json({'items': [], 'totalCount': 0})
          : json(conversation());
    });
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: QuestionThread(api: api, id: '9'),
      ),
    );
    await tester.pumpAndSettle();
    await tester.enterText(
      find.byKey(const ValueKey('support-reply')),
      'My reply',
    );
    await tester.pump();
    await tester.tap(find.byTooltip('Send Reply'));
    await tester.pump();
    await tester.tap(find.byTooltip('Send Reply'));
    await tester.pump();
    expect(writes, 1);
    pending.complete(json(conversation()));
    await tester.pumpAndSettle();
  });

  testWidgets('Resume updates a closed conversation without losing its draft', (
    tester,
  ) async {
    var status = 'Open';
    var reads = 0;
    final api = await memberApi((request) async {
      if (request.url.path.endsWith('/replies')) {
        return json({'items': [], 'totalCount': 0});
      }
      reads++;
      return json(conversation(status: status));
    });
    addTearDown(api.dispose);
    await tester.pumpWidget(
      MaterialApp(
        home: QuestionThread(api: api, id: '9'),
      ),
    );
    await tester.pumpAndSettle();
    await tester.enterText(
      find.byKey(const ValueKey('support-reply')),
      'Keep this draft',
    );
    await tester.pump();
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.hidden);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.paused);
    final before = reads;
    await tester.pump(const Duration(seconds: 16));
    expect(reads, before);
    status = 'Closed';
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.hidden);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
    await tester.pumpAndSettle();
    expect(find.text('This conversation is closed'), findsOneWidget);
    expect(find.byKey(const ValueKey('support-reply')), findsNothing);
    status = 'Open';
    await tester.tap(find.byTooltip('Refresh conversation'));
    await tester.pumpAndSettle();
    expect(
      tester
          .widget<TextFormField>(find.byKey(const ValueKey('support-reply')))
          .controller!
          .text,
      'Keep this draft',
    );
  });

  testWidgets(
    'Earlier replies load from the server without duplicate messages',
    (tester) async {
      tester.view.physicalSize = const Size(390, 2200);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final pages = <String>[];
      final api = await memberApi((request) async {
        if (!request.url.path.endsWith('/replies')) return json(conversation());
        final page = request.url.queryParameters['page']!;
        pages.add(page);
        return json({
          'items': page == '1'
              ? [for (var id = 13; id > 1; id--) message(id)]
              : [message(2), message(1)],
          'totalCount': 13,
        });
      });
      addTearDown(api.dispose);
      await tester.pumpWidget(
        MaterialApp(
          home: QuestionThread(api: api, id: '9'),
        ),
      );
      await tester.pumpAndSettle();
      await tester.ensureVisible(find.text('Load earlier replies'));
      await tester.tap(find.text('Load earlier replies'));
      await tester.pumpAndSettle();
      expect(pages, ['1', '2']);
      expect(find.text('Message 2'), findsOneWidget);
      expect(find.text('Load earlier replies'), findsNothing);
      expect(find.byType(SupportMessageBubble), findsNWidgets(14));
    },
  );

  testWidgets(
    'Conversation list uses the latest reply and keeps server search and filters',
    (tester) async {
      final requests = <Uri>[];
      final api = await memberApi((request) async {
        requests.add(request.url);
        return json({
          'items': [
            {
              ...conversation(),
              'lastReplyPreview': 'We can help with your application.',
              'lastReplyAtUtc': '2026-11-30T03:00:00Z',
            },
          ],
          'totalCount': 1,
        });
      });
      addTearDown(api.dispose);
      await tester.pumpWidget(MaterialApp(home: QuestionsPage(api: api)));
      await tester.pumpAndSettle();
      expect(find.text('We can help with your application.'), findsOneWidget);
      expect(find.text('New Question'), findsOneWidget);
      await tester.enterText(find.byType(TextField), 'volunteering');
      await tester.testTextInput.receiveAction(TextInputAction.search);
      await tester.pumpAndSettle();
      await tester.tap(find.byType(DropdownButtonFormField<String>));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Closed').last);
      await tester.pumpAndSettle();
      expect(requests.last.queryParameters, {
        'page': '1',
        'pageSize': '12',
        'search': 'volunteering',
        'status': 'Closed',
      });
    },
  );
}
