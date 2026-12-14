import 'package:flutter/material.dart';

import 'api.dart';
import 'member_records.dart';
import 'ui.dart';

class SupportStatus extends StatelessWidget {
  const SupportStatus(this.status, {super.key});
  final String status;
  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      color: status == 'Closed'
          ? edge
          : status == 'InProgress'
          ? peach
          : mint,
      borderRadius: BorderRadius.circular(30),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      child: Text(
        questionStatuses[status] ?? status,
        style: TextStyle(
          color: status == 'Closed' ? muted : teal,
          fontSize: 12,
          fontWeight: FontWeight.w700,
        ),
      ),
    ),
  );
}

class SupportConversationTile extends StatelessWidget {
  const SupportConversationTile({
    super.key,
    required this.row,
    required this.onTap,
  });
  final Json row;
  final VoidCallback onTap;
  @override
  Widget build(BuildContext context) {
    final preview = row.str('lastReplyPreview');
    final date = row.str('lastReplyAtUtc', row.str('createdAtUtc'));
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const CircleAvatar(
                    radius: 18,
                    backgroundColor: mint,
                    child: Icon(
                      Icons.chat_bubble_outline_rounded,
                      color: teal,
                      size: 18,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Text(
                      row.str('subject'),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                  ),
                  const Icon(Icons.chevron_right, color: muted, size: 20),
                ],
              ),
              const SizedBox(height: 12),
              Text(
                preview.isEmpty ? row.str('content') : preview,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(color: muted),
              ),
              const SizedBox(height: 12),
              Wrap(
                spacing: 10,
                runSpacing: 8,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  SupportStatus(row.str('status')),
                  if (date.isNotEmpty)
                    Text(
                      '${preview.isEmpty ? 'Created' : 'Latest reply'} ${dateLabel(date)}',
                      style: Theme.of(context).textTheme.bodySmall
                          ?.copyWith(color: muted),
                    ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class SupportRecipient extends StatelessWidget {
  const SupportRecipient({super.key});
  @override
  Widget build(BuildContext context) => Panel(
    child: Row(
      children: [
        const CircleAvatar(
          radius: 24,
          backgroundColor: mint,
          child: Icon(Icons.support_agent_rounded, color: teal, size: 26),
        ),
        const SizedBox(width: 13),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Give-AID Support',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 4),
              const Text(
                'Tell us what you need help with. Follow the reply here.',
                style: TextStyle(color: muted),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}

/// Receives the route's controllers so hot reload keeps an existing draft.
class SupportCompose extends StatefulWidget {
  const SupportCompose({
    super.key,
    required this.formKey,
    required this.subject,
    required this.message,
    required this.busy,
    required this.onSend,
    this.error,
  });
  final GlobalKey<FormState> formKey;
  final TextEditingController subject;
  final TextEditingController message;
  final bool busy;
  final Object? error;
  final VoidCallback onSend;
  @override
  State<SupportCompose> createState() => _SupportComposeState();
}

class _SupportComposeState extends State<SupportCompose> {
  bool allowExit = false;
  final errorKey = GlobalKey();
  @override
  void didUpdateWidget(covariant SupportCompose oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.error != null && widget.error != oldWidget.error) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        final target = errorKey.currentContext;
        if (target != null && target.mounted) {
          Scrollable.ensureVisible(target, alignment: .3);
        }
      });
    }
  }

  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: Listenable.merge([widget.subject, widget.message]),
    builder: (context, _) => PopScope(
      canPop:
          allowExit ||
          (!widget.busy &&
              widget.subject.text.isEmpty &&
              widget.message.text.isEmpty),
      onPopInvokedWithResult: (didPop, result) async {
        if (didPop || widget.busy) return;
        final discard = await showDialog<bool>(
          context: context,
          builder: (context) => AlertDialog(
            title: const Text('Discard this question?'),
            content: const Text('Your message has not been sent.'),
            actions: [
              TextButton(
                onPressed: () => Navigator.pop(context, false),
                child: const Text('Keep writing'),
              ),
              FilledButton(
                onPressed: () => Navigator.pop(context, true),
                child: const Text('Discard'),
              ),
            ],
          ),
        );
        if (discard != true || !mounted) return;
        setState(() => allowExit = true);
        WidgetsBinding.instance.addPostFrameCallback((_) {
          if (mounted) Navigator.pop(context);
        });
      },
      child: AppPage(
        title: 'New Question',
        body: Form(
          key: widget.formKey,
          child: PageScroll(
            footer: ActionFooter(
              button: FilledButton.icon(
                onPressed: widget.busy ? null : widget.onSend,
                icon: widget.busy
                    ? const SizedBox.square(
                        dimension: 18,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : const Icon(Icons.send_rounded, size: 19),
                label: Text(widget.busy ? 'Submitting…' : 'Submit Question'),
              ),
            ),
            children: [
              Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  const SupportRecipient(),
                  const SizedBox(height: 8),
                  TextFormField(
                    key: const ValueKey('question-subject'),
                    controller: widget.subject,
                    readOnly: widget.busy,
                    maxLength: 200,
                    textInputAction: TextInputAction.next,
                    textCapitalization: TextCapitalization.sentences,
                    decoration: const InputDecoration(
                      labelText: 'Subject',
                      hintText: 'What is your question about?',
                      counterText: '',
                      errorMaxLines: 2,
                    ),
                    validator: (value) => value == null || value.trim().isEmpty
                        ? 'Please enter a subject.'
                        : null,
                  ),
                  const SizedBox(height: 18),
                  TextFormField(
                    key: const ValueKey('question-content'),
                    controller: widget.message,
                    readOnly: widget.busy,
                    maxLength: 4000,
                    minLines: 6,
                    maxLines: 10,
                    keyboardType: TextInputType.multiline,
                    textInputAction: TextInputAction.newline,
                    textCapitalization: TextCapitalization.sentences,
                    textAlignVertical: TextAlignVertical.top,
                    decoration: const InputDecoration(
                      labelText: 'Your Question',
                      hintText: 'Add a few details so we can help you.',
                      alignLabelWithHint: true,
                      errorMaxLines: 2,
                    ),
                    validator: (value) => value == null || value.trim().isEmpty
                        ? 'Please enter your question.'
                        : null,
                  ),
                  const SizedBox(height: 10),
                  Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Icon(Icons.lock_outline, size: 16, color: muted),
                      const SizedBox(width: 7),
                      Expanded(
                        child: Text(
                          'Shared only with you and the Give-AID team.',
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(color: muted),
                        ),
                      ),
                    ],
                  ),
                  if (widget.error != null)
                    Padding(
                      key: errorKey,
                      padding: const EdgeInsets.only(top: 12),
                      child: Semantics(
                        liveRegion: true,
                        child: PageMessage('${widget.error}'),
                      ),
                    ),
                ],
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class SupportMessageBubble extends StatelessWidget {
  const SupportMessageBubble({
    super.key,
    required this.message,
    this.original = false,
  });
  final Json message;
  final bool original;
  @override
  Widget build(BuildContext context) {
    final team = message.flag('isAdmin');
    return Align(
      alignment: team ? Alignment.centerLeft : Alignment.centerRight,
      child: FractionallySizedBox(
        widthFactor: .9,
        child: Container(
          margin: const EdgeInsets.only(bottom: 14),
          padding: const EdgeInsets.all(14),
          decoration: BoxDecoration(
            color: team ? Colors.white : mint,
            border: team ? Border.all(color: edge) : null,
            borderRadius: BorderRadius.only(
              topLeft: const Radius.circular(18),
              topRight: const Radius.circular(18),
              bottomLeft: Radius.circular(team ? 4 : 18),
              bottomRight: Radius.circular(team ? 18 : 4),
            ),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                team ? message.str('senderName', 'Give-AID Support') : 'You',
                style: const TextStyle(
                  color: teal,
                  fontWeight: FontWeight.w700,
                  fontSize: 13,
                ),
              ),
              if (team)
                const Text(
                  'Give-AID team',
                  style: TextStyle(color: muted, fontSize: 11),
                ),
              if (original)
                const Text(
                  'Original question',
                  style: TextStyle(color: muted, fontSize: 11),
                ),
              const SizedBox(height: 7),
              SelectionArea(
                child: Text(
                  message.str('content'),
                  style: const TextStyle(height: 1.5),
                ),
              ),
              if (message.str('createdAtUtc').isNotEmpty) ...[
                const SizedBox(height: 8),
                Text(
                  dateLabel(message.str('createdAtUtc'), time: true),
                  style: const TextStyle(color: muted, fontSize: 11),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class SupportReplyBox extends StatelessWidget {
  const SupportReplyBox({
    super.key,
    required this.controller,
    required this.onSend,
    required this.enabled,
    required this.busy,
    this.compact = false,
  });
  final TextEditingController controller;
  final VoidCallback onSend;
  final bool enabled;
  final bool busy;
  final bool compact;
  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: const BoxDecoration(
      color: Colors.white,
      border: Border(top: BorderSide(color: edge)),
    ),
    child: Padding(
      padding: const EdgeInsets.fromLTRB(14, 10, 14, 8),
      child: ValueListenableBuilder<TextEditingValue>(
        valueListenable: controller,
        builder: (context, value, _) => Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Expanded(
              child: TextFormField(
                key: const ValueKey('support-reply'),
                controller: controller,
                readOnly: busy,
                minLines: 1,
                maxLines: compact ? 1 : 3,
                maxLength: 4000,
                keyboardType: TextInputType.multiline,
                textInputAction: TextInputAction.newline,
                textCapitalization: TextCapitalization.sentences,
                decoration: InputDecoration(
                  labelText: 'Your Reply',
                  hintText: 'Write your reply…',
                  alignLabelWithHint: true,
                  counterText: compact
                      ? ''
                      : '${value.text.characters.length}/4000',
                ),
              ),
            ),
            const SizedBox(width: 8),
            Padding(
              padding: const EdgeInsets.only(top: 5),
              child: IconButton.filled(
                tooltip: 'Send Reply',
                onPressed: enabled && !busy && value.text.trim().isNotEmpty
                    ? onSend
                    : null,
                icon: busy
                    ? const SizedBox.square(
                        dimension: 19,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : const Icon(Icons.send_rounded, size: 21),
              ),
            ),
          ],
        ),
      ),
    ),
  );
}
