import 'package:flutter/material.dart';

import 'api.dart';
import 'ui.dart';

const registrationStatuses = {
  'Pending': 'Pending Review',
  'Approved': 'Approved',
  'Rejected': 'Rejected',
  'Cancelled': 'Canceled',
};
const questionStatuses = {
  'Open': 'Awaiting Reply',
  'InProgress': 'In Progress',
  'Resolved': 'Resolved',
  'Closed': 'Closed',
};
const applicationStatuses = {
  'Submitted': 'Submitted',
  'Screened': 'Shortlisted',
  'InterviewScheduled': 'Interview Scheduled',
  'Accepted': 'Selected',
  'Rejected': 'Not Selected',
};

/// The member lists share server filtering, pagination and pull-to-refresh.
class MemberRecords extends StatefulWidget {
  const MemberRecords({
    super.key,
    required this.api,
    required this.endpoint,
    required this.statuses,
    required this.searchHint,
    required this.empty,
    required this.row,
    this.revision = 0,
    this.header,
  });
  final GiveAidApi api;
  final String endpoint;
  final Map<String, String> statuses;
  final String? searchHint;
  final String empty;
  final Widget Function(BuildContext, Json) row;
  final int revision;
  final Widget? header;
  @override
  State<MemberRecords> createState() => _MemberRecordsState();
}

class _MemberRecordsState extends State<MemberRecords> {
  String status = '';
  @override
  Widget build(BuildContext context) => ResultList(
    queryKey: (status, widget.revision),
    searchHint: widget.searchHint,
    empty: status.isEmpty
        ? widget.empty
        : 'No matching results. Try another search or status.',
    countLabel: (count) => '$count ${count == 1 ? 'result' : 'results'}',
    header: Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (widget.header != null) widget.header!,
          DropdownButtonFormField<String>(
            key: ValueKey(status),
            initialValue: status,
            decoration: const InputDecoration(labelText: 'Status'),
            items: [
              const DropdownMenuItem(value: '', child: Text('All statuses')),
              for (final entry in widget.statuses.entries)
                DropdownMenuItem(value: entry.key, child: Text(entry.value)),
            ],
            onChanged: (value) => setState(() => status = value ?? ''),
          ),
        ],
      ),
    ),
    load: (page, search) => widget.api.get(
      widget.endpoint,
      member: true,
      query: {
        'page': '$page',
        'pageSize': '12',
        if (search.isNotEmpty) 'search': search,
        if (status.isNotEmpty) 'status': status,
      },
    ),
    row: widget.row,
  );
}
