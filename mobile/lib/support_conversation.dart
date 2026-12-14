import 'dart:async';

import 'package:flutter/material.dart';

import 'api.dart';
import 'support_ui.dart';
import 'ui.dart';

class SupportConversation extends StatefulWidget {
  const SupportConversation({
    super.key,
    required this.api,
    required this.id,
    required this.draft,
    required this.onNewQuestion,
  });
  final GiveAidApi api;
  final String id;
  final TextEditingController draft;
  final VoidCallback onNewQuestion;
  @override
  State<SupportConversation> createState() => _SupportConversationState();
}

class _SupportConversationState extends State<SupportConversation>
    with WidgetsBindingObserver {
  final scroll = ScrollController();
  final messages = <String, Json>{};
  Json? conversation;
  Timer? polling;
  bool refreshing = false;
  bool loadingOlder = false;
  bool sending = false;
  bool jumpToLatest = false;
  bool active =
      WidgetsBinding.instance.lifecycleState == AppLifecycleState.resumed;
  int requestId = 0;
  int totalReplies = 0;
  int nextOlderPage = 2;
  String latestMarker = '';
  String? sendError;
  Object? loadError;

  String get path => '/api/queries/${Uri.encodeComponent(widget.id)}';
  bool get closed => conversation?.str('status') == 'Closed';
  bool get hasOlder => messages.length < totalReplies;
  String messageKey(Json row) => row.str('id').isNotEmpty
      ? row.str('id')
      : '${row.str('createdAtUtc')}:${row.str('content')}';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    unawaited(refresh());
    startPolling();
  }

  void startPolling() {
    polling?.cancel();
    if (!active) return;
    polling = Timer.periodic(const Duration(seconds: 15), (_) {
      if (mounted && active && ModalRoute.of(context)?.isCurrent == true) {
        unawaited(refresh(automatic: true));
      }
    });
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    active = state == AppLifecycleState.resumed;
    if (!active) {
      polling?.cancel();
    } else {
      startPolling();
      unawaited(refresh(automatic: true));
    }
  }

  void goToLatest() {
    if (!mounted) return;
    setState(() => jumpToLatest = false);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (scroll.hasClients) {
        unawaited(
          scroll.animateTo(
            0,
            duration: const Duration(milliseconds: 200),
            curve: Curves.easeOut,
          ),
        );
      }
    });
  }

  Future<void> refresh({bool automatic = false}) async {
    if (refreshing || sending || loadingOlder) return;
    final id = ++requestId;
    final nearBottom = !scroll.hasClients || scroll.offset < 60;
    setState(() {
      refreshing = true;
      if (!automatic) loadError = null;
    });
    try {
      final data = await Future.wait([
        widget.api.get(path, member: true),
        widget.api.get(
          '$path/replies',
          member: true,
          query: {'page': '1', 'pageSize': '12'},
        ),
      ]);
      if (!mounted || id != requestId) return;
      final items = data[1].rows('items');
      final total = int.tryParse(data[1].str('totalCount')) ?? items.length;
      final marker = items.isEmpty ? '' : messageKey(items.first);
      final changed = marker != latestMarker || total != totalReplies;
      setState(() {
        conversation = data[0];
        loadError = null;
        if (!automatic) sendError = null;
        for (final row in items) {
          messages[messageKey(row)] = row;
        }
        // New replies move offset-based page boundaries; refetch page 2 before advancing.
        if (changed) nextOlderPage = 2;
        if (changed && !nearBottom) jumpToLatest = true;
        latestMarker = marker;
        totalReplies = total;
      });
      if (nearBottom) goToLatest();
    } catch (failure) {
      if (mounted && id == requestId) setState(() => loadError = failure);
    } finally {
      if (mounted && id == requestId) setState(() => refreshing = false);
    }
  }

  Future<void> older() async {
    if (loadingOlder || refreshing || sending || !hasOlder) return;
    setState(() => loadingOlder = true);
    try {
      final data = await widget.api.get(
        '$path/replies',
        member: true,
        query: {'page': '$nextOlderPage', 'pageSize': '12'},
      );
      if (!mounted) return;
      setState(() {
        for (final row in data.rows('items')) {
          messages[messageKey(row)] = row;
        }
        totalReplies = int.tryParse(data.str('totalCount')) ?? messages.length;
        nextOlderPage++;
        loadError = null;
      });
    } catch (failure) {
      if (mounted) setState(() => loadError = failure);
    } finally {
      if (mounted) setState(() => loadingOlder = false);
    }
  }

  Future<void> send() async {
    final text = widget.draft.text.trim();
    if (sending ||
        refreshing ||
        loadingOlder ||
        closed ||
        conversation == null ||
        loadError != null ||
        text.isEmpty) {
      return;
    }
    setState(() {
      sending = true;
      sendError = null;
    });
    try {
      final updated = await widget.api.request(
        '$path/replies',
        method: 'POST',
        member: true,
        body: {'content': text, 'rowVersion': conversation!.str('rowVersion')},
      );
      if (!mounted) return;
      widget.draft.clear();
      setState(() {
        if (updated is Json) conversation = updated;
        sending = false;
      });
      await refresh();
      goToLatest();
    } catch (failure) {
      if (mounted) {
        setState(
          () => sendError = failure is ApiFailure && failure.status == 409
              ? 'This conversation changed. Refresh to review the latest replies before sending again.'
              : '$failure',
        );
      }
    } finally {
      if (mounted) setState(() => sending = false);
    }
  }

  @override
  void dispose() {
    requestId++;
    polling?.cancel();
    WidgetsBinding.instance.removeObserver(this);
    scroll.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Give-AID Support',
    actions: [
      IconButton(
        tooltip: 'Refresh conversation',
        onPressed: refreshing || sending || loadingOlder ? null : refresh,
        icon: const Icon(Icons.refresh_rounded),
      ),
    ],
    body: conversation == null
        ? refreshing
              ? const Center(child: CircularProgressIndicator())
              : PageScroll(
                  children: [PageMessage('$loadError', retry: refresh)],
                )
        : LayoutBuilder(
            builder: (context, constraints) {
              final compact = constraints.maxHeight < 300;
              final entries = messages.values.toList()
                ..sort((a, b) {
                  final date = b
                      .str('createdAtUtc')
                      .compareTo(a.str('createdAtUtc'));
                  return date != 0
                      ? date
                      : (int.tryParse(b.str('id')) ?? 0).compareTo(
                          int.tryParse(a.str('id')) ?? 0,
                        );
                });
              final content = <Widget>[
                if (sendError != null)
                  Semantics(liveRegion: true, child: PageMessage(sendError!)),
                if (loadError != null)
                  PageMessage('$loadError', retry: refresh),
                for (final message in entries)
                  SupportMessageBubble(
                    key: ValueKey('support-message-${messageKey(message)}'),
                    message: message,
                  ),
                if (loadingOlder)
                  const Padding(
                    padding: EdgeInsets.all(12),
                    child: Center(child: CircularProgressIndicator()),
                  ),
                if (hasOlder && !loadingOlder)
                  Center(
                    child: TextButton.icon(
                      onPressed: refreshing || sending ? null : older,
                      icon: const Icon(Icons.history, size: 18),
                      label: const Text('Load earlier replies'),
                    ),
                  ),
                if (entries.isEmpty)
                  const Padding(
                    padding: EdgeInsets.symmetric(vertical: 18),
                    child: Text(
                      'Your question has been received. Replies will appear here.',
                      textAlign: TextAlign.center,
                      style: TextStyle(color: muted),
                    ),
                  ),
                SupportMessageBubble(
                  original: true,
                  message: {
                    'content': conversation!.str('content'),
                    'createdAtUtc': conversation!.str('createdAtUtc'),
                    'isAdmin': false,
                  },
                ),
              ];
              return Column(
                children: [
                  Padding(
                    padding: EdgeInsets.fromLTRB(
                      18,
                      compact ? 4 : 12,
                      18,
                      compact ? 4 : 12,
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          conversation!.str('subject'),
                          maxLines: compact ? 1 : 2,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                        if (!compact) ...[
                          const SizedBox(height: 8),
                          SupportStatus(conversation!.str('status')),
                        ],
                      ],
                    ),
                  ),
                  if (refreshing) const LinearProgressIndicator(minHeight: 2),
                  if (jumpToLatest)
                    TextButton.icon(
                      onPressed: goToLatest,
                      icon: const Icon(Icons.arrow_downward, size: 16),
                      label: const Text('Jump to latest'),
                    ),
                  Expanded(
                    child: RefreshIndicator(
                      onRefresh: refresh,
                      child: ListView(
                        key: const ValueKey('support-messages'),
                        controller: scroll,
                        reverse: true,
                        physics: const AlwaysScrollableScrollPhysics(),
                        keyboardDismissBehavior:
                            ScrollViewKeyboardDismissBehavior.onDrag,
                        padding: const EdgeInsets.fromLTRB(14, 16, 14, 8),
                        children: content,
                      ),
                    ),
                  ),
                  if (closed)
                    Container(
                      width: double.infinity,
                      color: Colors.white,
                      padding: const EdgeInsets.fromLTRB(16, 12, 16, 10),
                      child: Column(
                        children: [
                          const Wrap(
                            spacing: 7,
                            crossAxisAlignment: WrapCrossAlignment.center,
                            children: [
                              Icon(Icons.lock_outline, color: muted, size: 18),
                              Text('This conversation is closed'),
                            ],
                          ),
                          TextButton(
                            onPressed: widget.onNewQuestion,
                            child: const Text('Start a New Question'),
                          ),
                        ],
                      ),
                    )
                  else
                    SupportReplyBox(
                      controller: widget.draft,
                      onSend: send,
                      enabled:
                          !refreshing && !loadingOlder && loadError == null,
                      busy: sending,
                      compact: compact,
                    ),
                ],
              );
            },
          ),
  );
}
