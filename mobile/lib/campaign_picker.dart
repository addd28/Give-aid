import 'package:flutter/material.dart';

import 'api.dart';
import 'ui.dart';

bool canJoinActivity(Json row, {DateTime? now}) =>
    const ['Upcoming', 'Ongoing'].contains(row.str('status')) &&
    (DateTime.tryParse(row.str('endsAtUtc'))?.isAfter(now ?? DateTime.now()) ??
        false);

bool canInviteCampaign(Json row, {DateTime? now}) {
  final at = now ?? DateTime.now();
  final opens = DateTime.tryParse(row.str('donationOpensAtUtc'));
  final closes = DateTime.tryParse(row.str('donationClosesAtUtc'));
  return canJoinActivity(row, now: at) &&
      row.flag('acceptsDonations') &&
      row.str('currency') == 'USD' &&
      (amountCents(row.str('targetAmount')) ?? BigInt.zero) > BigInt.zero &&
      opens != null &&
      !opens.isAfter(at) &&
      closes != null &&
      closes.isAfter(at);
}

/// Page both statuses independently: expired legacy rows must not hide later choices.
class EligibleCampaignPicker extends StatefulWidget {
  const EligibleCampaignPicker({
    super.key,
    required this.api,
    required this.onSelected,
    this.invitations = false,
    this.header,
  });
  final GiveAidApi api;
  final bool invitations;
  final Widget? header;
  final Future<void> Function(Json) onSelected;
  @override
  State<EligibleCampaignPicker> createState() => _EligibleCampaignPickerState();
}

class _EligibleCampaignPickerState extends State<EligibleCampaignPicker>
    with WidgetsBindingObserver {
  final search = TextEditingController();
  final rows = <String, Json>{};
  int page = 0;
  int requestId = 0;
  bool busy = false;
  bool more = true;
  Object? error;
  String term = '';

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

  Future<void> fetch({bool reset = false}) async {
    if (busy && !reset) return;
    final id = ++requestId;
    final next = reset ? 1 : page + 1;
    if (reset) term = search.text.trim();
    setState(() {
      busy = true;
      error = null;
      if (reset) rows.clear();
    });
    try {
      final results = await Future.wait([
        for (final status in const ['Upcoming', 'Ongoing'])
          widget.api.get(
            '/api/programmes',
            query: {
              'page': '$next',
              'pageSize': '12',
              'status': status,
              'sort': widget.invitations ? 'ending-soon' : 'soonest',
              if (term.isNotEmpty) 'search': term,
              if (widget.invitations) 'acceptsDonations': 'true',
            },
          ),
      ]);
      if (!mounted || id != requestId) return;
      setState(() {
        for (final result in results) {
          for (final row in result.rows('items')) {
            if (widget.invitations
                ? canInviteCampaign(row)
                : canJoinActivity(row)) {
              rows[row.str('id')] = row;
            }
          }
        }
        more = results.any(
          (result) => (int.tryParse(result.str('totalCount')) ?? 0) > next * 12,
        );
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
      padding: const EdgeInsets.all(20),
      physics: const AlwaysScrollableScrollPhysics(),
      children: [
        if (widget.header != null) widget.header!,
        TextField(
          controller: search,
          maxLength: 100,
          textInputAction: TextInputAction.search,
          onSubmitted: (_) => fetch(reset: true),
          decoration: InputDecoration(
            hintText: 'Find a Campaign',
            counterText: '',
            prefixIcon: const Icon(Icons.search),
            suffixIcon: IconButton(
              tooltip: 'Search',
              icon: const Icon(Icons.arrow_forward),
              onPressed: () => fetch(reset: true),
            ),
          ),
        ),
        const SizedBox(height: 12),
        Text(
          widget.invitations
              ? 'Choose an upcoming or ongoing campaign accepting donations now.'
              : 'Choose an upcoming or ongoing activity that has not ended.',
        ),
        const SizedBox(height: 16),
        for (final row in rows.values)
          LinkTile(
            icon: widget.invitations
                ? Icons.send_outlined
                : Icons.event_available_outlined,
            title: row.str('title'),
            subtitle:
                '${statusLabel(row.str('status'))} · Ends ${dateLabel(row.str('endsAtUtc'))}',
            onTap: () async {
              await widget.onSelected(row);
              if (mounted) fetch(reset: true);
            },
          ),
        if (busy) const Center(child: CircularProgressIndicator()),
        if (error != null)
          PageMessage('$error', retry: () => fetch(reset: page == 0)),
        if (!busy && error == null && rows.isEmpty)
          PageMessage(
            widget.invitations
                ? 'No campaigns are accepting donation invitations here.'
                : 'No activities are available here.',
          ),
        if (!busy && error == null && more)
          OutlinedButton(
            onPressed: fetch,
            child: const Text('Load more campaigns'),
          ),
      ],
    ),
  );
}
