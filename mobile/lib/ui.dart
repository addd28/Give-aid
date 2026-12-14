import 'package:flutter/material.dart';
import 'package:flutter_widget_from_html_core/flutter_widget_from_html_core.dart';
import 'package:share_plus/share_plus.dart';
import 'package:url_launcher/url_launcher.dart';

import 'api.dart';

export 'money.dart';

const navy = Color(0xFF24473D);
const ink = Color(0xFF22362F);
const muted = Color(0xFF566862);
const canvas = Color(0xFFFAF7F0);
const mint = Color(0xFFDCE8DD);
const teal = Color(0xFF356859);
const terracotta = Color(0xFFB86342);
const peach = Color(0xFFE7AA8D);
const edge = Color(0xFFD7DED5);

Future<T?> showPage<T>(BuildContext context, Widget page) =>
    Navigator.of(context).push<T>(MaterialPageRoute(builder: (_) => page));

void notice(BuildContext context, Object message) {
  ScaffoldMessenger.of(context)
      .showSnackBar(SnackBar(content: Text('$message')));
}

Uri? webUri(Uri base, String value) {
  if (value.trim().isEmpty) return null;
  final parsed = Uri.tryParse(value);
  if (parsed == null) return null;
  final target = base.resolveUri(parsed);
  return (target.scheme == 'https' || target.scheme == 'http') &&
          target.host.isNotEmpty &&
          target.userInfo.isEmpty
      ? target
      : null;
}

Future<bool> openExternal(BuildContext context, Uri? uri) async {
  try {
    if (uri != null &&
        await launchUrl(uri, mode: LaunchMode.externalApplication)) {
      return true;
    }
  } catch (_) {}
  if (context.mounted) notice(context, 'This link could not be opened.');
  return false;
}

Future<void> shareLink(BuildContext context, Uri uri, String title) async {
  final render = context.findRenderObject();
  try {
    await SharePlus.instance.share(
      ShareParams(
        text: '$title\n$uri',
        sharePositionOrigin: render is RenderBox && render.hasSize
            ? render.localToGlobal(Offset.zero) & render.size
            : null,
      ),
    );
  } catch (_) {
    if (context.mounted) notice(context, 'This link could not be shared.');
  }
}

Future<void> shareFile(
  BuildContext context,
  XFile file, {
  required String name,
}) async {
  final render = context.findRenderObject();
  try {
    await SharePlus.instance.share(
      ShareParams(
        files: [file],
        fileNameOverrides: [name],
        sharePositionOrigin: render is RenderBox && render.hasSize
            ? render.localToGlobal(Offset.zero) & render.size
            : null,
      ),
    );
  } catch (_) {
    if (context.mounted) {
      notice(context, 'This document could not be opened or saved.');
    }
  }
}

String dateLabel(String raw, {bool time = false}) {
  final date = DateTime.tryParse(raw)?.toUtc().add(const Duration(hours: 7));
  if (date == null) return '';
  const months = [
    'Jan',
    'Feb',
    'Mar',
    'Apr',
    'May',
    'Jun',
    'Jul',
    'Aug',
    'Sep',
    'Oct',
    'Nov',
    'Dec',
  ];
  final day = '${months[date.month - 1]} ${date.day}, ${date.year}';
  return time
      ? '$day · ${date.hour % 12 == 0 ? 12 : date.hour % 12}:${date.minute.toString().padLeft(2, '0')} ${date.hour < 12 ? 'AM' : 'PM'} (UTC+7)'
      : day;
}

String statusLabel(String status) => switch (status) {
  'Ongoing' => 'In progress',
  'InterviewScheduled' => 'Interview scheduled',
  'InProgress' => 'In progress',
  'Cancelled' => 'Canceled',
  _ => status,
};

class AppPage extends StatelessWidget {
  const AppPage({
    super.key,
    required this.title,
    required this.body,
    this.actions = const [],
  });
  final String title;
  final Widget body;
  final List<Widget> actions;
  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text(title), actions: actions),
    body: SafeArea(
      top: false,
      child: Align(
        alignment: Alignment.topCenter,
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 680),
          child: body,
        ),
      ),
    ),
  );
}

class PageScroll extends StatelessWidget {
  const PageScroll({super.key, required this.children, this.footer});
  final List<Widget> children;
  final Widget? footer;

  Widget _scroll({bool includeFooter = false}) => ListView(
    keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
    padding: const EdgeInsets.fromLTRB(20, 12, 20, 28),
    children: includeFooter ? [...children, footer!] : children,
  );

  @override
  Widget build(BuildContext context) => footer == null
      ? _scroll()
      : LayoutBuilder(
          builder: (context, constraints) {
            final docked = constraints.maxHeight >= 320;
            return Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Expanded(child: _scroll(includeFooter: !docked)),
                if (docked) footer!,
              ],
            );
          },
        );
}

class ActionFooter extends StatelessWidget {
  const ActionFooter({super.key, required this.button, this.caption});
  final Widget button;
  final Widget? caption;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: const BoxDecoration(
      color: Colors.white,
      border: Border(top: BorderSide(color: edge)),
    ),
    child: Padding(
      padding: const EdgeInsets.fromLTRB(20, 8, 20, 10),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (caption != null) ...[caption!, const SizedBox(height: 4)],
          button,
        ],
      ),
    ),
  );
}

class SectionTitle extends StatelessWidget {
  const SectionTitle(this.title, {super.key, this.action, this.onAction});
  final String title;
  final String? action;
  final VoidCallback? onAction;
  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(top: 16, bottom: 12),
    child: Row(
      children: [
        Expanded(
          child: Semantics(
            header: true,
            child: Text(title, style: Theme.of(context).textTheme.titleLarge),
          ),
        ),
        if (action != null)
          TextButton.icon(
            onPressed: onAction,
            iconAlignment: IconAlignment.end,
            icon: const Icon(Icons.arrow_forward_rounded, size: 16),
            label: Text(action!),
          ),
      ],
    ),
  );
}

class Panel extends StatelessWidget {
  const Panel({super.key, required this.child});
  final Widget child;
  @override
  Widget build(BuildContext context) => Card(
    margin: const EdgeInsets.only(bottom: 12),
    child: Padding(padding: const EdgeInsets.all(16), child: child),
  );
}

class StatusTag extends StatelessWidget {
  const StatusTag(this.label, {super.key});
  final String label;
  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      color: mint,
      borderRadius: BorderRadius.circular(32),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      child: Text(
        label,
        style: const TextStyle(
          fontWeight: FontWeight.w700,
          color: navy,
          fontSize: 12,
        ),
      ),
    ),
  );
}

class PageMessage extends StatelessWidget {
  const PageMessage(this.text, {super.key, this.retry});
  final String text;
  final VoidCallback? retry;
  @override
  Widget build(BuildContext context) => Panel(
    child: Column(
      children: [
        Icon(
          retry == null ? Icons.inbox_outlined : Icons.info_outline,
          color: muted,
        ),
        const SizedBox(height: 8),
        Text(text, textAlign: TextAlign.center),
        if (retry != null)
          TextButton(onPressed: retry, child: const Text('Try again')),
      ],
    ),
  );
}

class AsyncContent<T> extends StatefulWidget {
  const AsyncContent({super.key, required this.load, required this.builder});
  final Future<T> Function() load;
  final Widget Function(T) builder;
  @override
  State<AsyncContent<T>> createState() => _AsyncContentState<T>();
}

class _AsyncContentState<T> extends State<AsyncContent<T>>
    with WidgetsBindingObserver {
  late Future<T> value = widget.load();
  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) {
      setState(() => value = widget.load());
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => FutureBuilder<T>(
    future: value,
    builder: (context, snapshot) {
      if (snapshot.connectionState != ConnectionState.done) {
        return const Center(child: CircularProgressIndicator());
      }
      if (snapshot.hasError) {
        return Align(
          alignment: Alignment.topCenter,
          child: Padding(
            padding: const EdgeInsets.all(12),
            child: PageMessage(
              '${snapshot.error}',
              retry: () => setState(() => value = widget.load()),
            ),
          ),
        );
      }
      return widget.builder(snapshot.data as T);
    },
  );
}

typedef PageRequest = Future<Json> Function(int page, String search);

class ResultList extends StatefulWidget {
  const ResultList({
    super.key,
    required this.load,
    required this.row,
    required this.empty,
    this.searchHint,
    this.header,
    this.queryKey,
    this.countLabel,
  });
  final PageRequest load;
  final Widget Function(BuildContext, Json) row;
  final String empty;
  final String? searchHint;
  final Widget? header;
  final Object? queryKey;
  final String Function(int)? countLabel;
  @override
  State<ResultList> createState() => _ResultListState();
}

class _ResultListState extends State<ResultList> with WidgetsBindingObserver {
  final search = TextEditingController();
  final rows = <Json>[];
  int page = 1;
  int total = 0;
  int requestId = 0;
  String submittedSearch = '';
  bool busy = true;
  Object? error;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    fetch(reset: true);
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) fetch(reset: true);
  }

  @override
  void didUpdateWidget(covariant ResultList oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.queryKey != widget.queryKey) fetch(reset: true);
  }

  Future<void> fetch({bool reset = false}) async {
    final id = ++requestId;
    final next = reset ? 1 : page + 1;
    if (reset) submittedSearch = search.text.trim();
    setState(() {
      busy = true;
      error = null;
      if (reset) rows.clear();
    });
    try {
      final result = await widget.load(next, submittedSearch);
      if (!mounted || id != requestId) return;
      setState(() {
        rows.addAll(result.rows('items'));
        total = int.tryParse(result.str('totalCount')) ?? rows.length;
        page = next;
      });
    } catch (failure) {
      if (mounted && id == requestId) setState(() => error = failure);
    } finally {
      if (mounted && id == requestId) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    search.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => RefreshIndicator(
    onRefresh: () => fetch(reset: true),
    child: ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
      padding: const EdgeInsets.fromLTRB(20, 12, 20, 28),
      children: [
        if (widget.header != null) widget.header!,
        if (widget.searchHint case final hint?)
          Padding(
            padding: const EdgeInsets.only(bottom: 16),
            child: TextField(
              controller: search,
              maxLength: 100,
              textInputAction: TextInputAction.search,
              onSubmitted: (_) => fetch(reset: true),
              decoration: InputDecoration(
                hintText: hint,
                counterText: '',
                prefixIcon: const Icon(Icons.search),
                suffixIcon: IconButton(
                  tooltip: 'Search',
                  icon: const Icon(Icons.arrow_forward),
                  onPressed: () => fetch(reset: true),
                ),
              ),
            ),
          ),
        if (!busy && error == null && widget.countLabel != null)
          Padding(
            padding: const EdgeInsets.only(bottom: 8),
            child: Semantics(
              liveRegion: true,
              child: Text(
                widget.countLabel!(total),
                style: const TextStyle(
                  color: muted,
                  fontWeight: FontWeight.w700,
                ),
              ),
            ),
          ),
        for (final row in rows) widget.row(context, row),
        if (busy)
          const Padding(
            padding: EdgeInsets.all(24),
            child: Center(child: CircularProgressIndicator()),
          ),
        if (error != null)
          PageMessage('$error', retry: () => fetch(reset: rows.isEmpty)),
        if (!busy && error == null && rows.isEmpty) PageMessage(widget.empty),
        if (!busy && error == null && rows.length < total)
          OutlinedButton(onPressed: fetch, child: const Text('Load more')),
      ],
    ),
  );
}

class LinkTile extends StatelessWidget {
  const LinkTile({
    super.key,
    required this.icon,
    required this.title,
    this.subtitle,
    required this.onTap,
  });
  final IconData icon;
  final String title;
  final String? subtitle;
  final VoidCallback onTap;
  @override
  Widget build(BuildContext context) => Card(
    margin: const EdgeInsets.only(bottom: 8),
    child: ListTile(
      leading: Icon(icon, color: navy),
      title: Text(title),
      subtitle: subtitle == null ? null : Text(subtitle!),
      trailing: const Icon(Icons.chevron_right),
      onTap: onTap,
    ),
  );
}

class Cover extends StatelessWidget {
  const Cover(this.url, this.base, {super.key, this.height = 160});
  final String url;
  final Uri base;
  final double height;
  @override
  Widget build(BuildContext context) {
    final uri = webUri(base, url);
    final fallback = ColoredBox(
      color: mint,
      child: SizedBox(
        height: height,
        width: double.infinity,
        child: const Icon(
          Icons.volunteer_activism_outlined,
          color: navy,
          size: 40,
        ),
      ),
    );
    return uri == null
        ? fallback
        : Image.network(
            uri.toString(),
            height: height,
            width: double.infinity,
            fit: BoxFit.cover,
            errorBuilder: (_, _, _) => fallback,
          );
  }
}

class Article extends StatelessWidget {
  const Article({
    super.key,
    required this.base,
    this.html = '',
    this.plain = '',
  });
  final Uri base;
  final String html;
  final String plain;
  @override
  Widget build(BuildContext context) => html.trim().isEmpty
      ? Text(plain, style: Theme.of(context).textTheme.bodyLarge)
      : HtmlWidget(
          html,
          baseUrl: base,
          onTapUrl: (url) async {
            await openExternal(context, webUri(base, url));
            return true;
          },
          textStyle: Theme.of(context).textTheme.bodyLarge,
        );
}

class AppField extends StatelessWidget {
  const AppField(
    this.label,
    this.controller, {
    super.key,
    this.max = 150,
    this.lines = 1,
    this.requiredField = true,
    this.type,
    this.secret = false,
    this.validate,
    this.readOnly = false,
    this.inputAction,
    this.autofillHints,
    this.suffixText,
    this.prefixIcon,
    this.suffixIcon,
  });
  final String label;
  final TextEditingController controller;
  final int max;
  final int lines;
  final bool requiredField;
  final TextInputType? type;
  final bool secret;
  final String? Function(String)? validate;
  final bool readOnly;
  final TextInputAction? inputAction;
  final Iterable<String>? autofillHints;
  final String? suffixText;
  final Widget? prefixIcon;
  final Widget? suffixIcon;
  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(bottom: 12),
    child: TextFormField(
      controller: controller,
      maxLength: max,
      maxLines: lines,
      keyboardType: type,
      obscureText: secret,
      readOnly: readOnly,
      textInputAction: inputAction,
      autofillHints: autofillHints,
      decoration: InputDecoration(
        labelText: label,
        suffixText: suffixText,
        prefixIcon: prefixIcon,
        suffixIcon: suffixIcon,
        counterText: '',
        errorMaxLines: 3,
      ),
      validator: (value) {
        final text = value?.trim() ?? '';
        if (requiredField && text.isEmpty) return 'Enter $label.';
        if (text.isNotEmpty &&
            type == TextInputType.emailAddress &&
            !RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$').hasMatch(text)) {
          return 'Enter a valid email address.';
        }
        return validate?.call(text);
      },
    ),
  );
}
