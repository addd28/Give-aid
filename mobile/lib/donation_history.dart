import 'package:flutter/material.dart';

import 'api.dart';
import 'ui.dart';

class CampaignDonations extends StatefulWidget {
  const CampaignDonations({super.key, required this.api, required this.path});
  final GiveAidApi api;
  final String path;
  @override
  State<CampaignDonations> createState() => _CampaignDonationsState();
}

class _CampaignDonationsState extends State<CampaignDonations> {
  Map<String, String> filters = {};
  String search = '';
  String get endpoint => '/api${widget.path}/donations';

  Future<void> editFilters() async {
    final result = await showPage<Map<String, String>>(
      context,
      DonationFilters(filters: filters),
    );
    if (result != null && mounted) {
      setState(() => filters = result);
    }
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Donation History',
    actions: [
      IconButton(
        tooltip: 'Export report',
        icon: const Icon(Icons.file_download_outlined),
        onPressed: () => openExternal(
          context,
          widget.api.apiUri('$endpoint/export', {
            ...filters,
            if (search.isNotEmpty) 'search': search,
          }),
        ),
      ),
    ],
    body: ResultList(
      queryKey: filters,
      searchHint: 'Search donor names',
      countLabel: (count) =>
          '$count paid ${count == 1 ? 'contribution' : 'contributions'}',
      header: Align(
        alignment: Alignment.centerLeft,
        child: OutlinedButton.icon(
          onPressed: editFilters,
          icon: const Icon(Icons.tune, size: 18),
          label: Text(
            filters.isEmpty ? 'More filters' : 'Filters (${filters.length})',
          ),
        ),
      ),
      empty: 'No donations match your search.',
      load: (page, term) {
        search = term;
        return widget.api.get(
          endpoint,
          query: {
            ...filters,
            'page': '$page',
            if (term.isNotEmpty) 'search': term,
          },
        );
      },
      row: (_, row) => Panel(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              row.flag('isAnonymous')
                  ? 'Anonymous Donor'
                  : row.str('donorName'),
              style: Theme.of(context).textTheme.titleMedium,
            ),
            const SizedBox(height: 5),
            Text(
              money(row.str('amount'), row.str('currency', 'USD')),
              style: const TextStyle(color: teal, fontWeight: FontWeight.w800),
            ),
            if (row.str('paidAtUtc').isNotEmpty)
              Text(dateLabel(row.str('paidAtUtc'), time: true)),
          ],
        ),
      ),
    ),
  );
}

class DonationFilters extends StatefulWidget {
  const DonationFilters({super.key, required this.filters});
  final Map<String, String> filters;
  @override
  State<DonationFilters> createState() => _DonationFiltersState();
}

class _DonationFiltersState extends State<DonationFilters> {
  final form = GlobalKey<FormState>();
  late final minimum = TextEditingController(text: widget.filters['minAmount']);
  late final maximum = TextEditingController(text: widget.filters['maxAmount']);
  late String anonymous = widget.filters['anonymous'] ?? '';
  late DateTime? from = DateTime.tryParse(widget.filters['fromDate'] ?? '');
  late DateTime? to = DateTime.tryParse(widget.filters['toDate'] ?? '');
  String? error;

  String? amountError(String value) =>
      value.isEmpty || amountCents(value) != null
      ? null
      : 'Enter an amount with up to 2 decimal places.';

  String dateQuery(DateTime date) =>
      '${date.year}-${date.month.toString().padLeft(2, '0')}-${date.day.toString().padLeft(2, '0')}';

  Future<void> pickDate(bool start) async {
    final result = await showDatePicker(
      context: context,
      initialDate: (start ? from : to) ?? DateTime.now(),
      firstDate: DateTime(1900),
      lastDate: DateTime(2200, 12, 31),
      helpText: start ? 'From Date (UTC)' : 'To Date (UTC)',
    );
    if (result != null && mounted) {
      setState(() {
        if (start) {
          from = result;
        } else {
          to = result;
        }
      });
    }
  }

  void apply() {
    if (!form.currentState!.validate()) return;
    final min = amountCents(minimum.text);
    final max = amountCents(maximum.text);
    final issue = from != null && to != null && from!.isAfter(to!)
        ? 'To Date must not precede From Date.'
        : min != null && max != null && min > max
        ? 'Maximum Amount must not be less than Minimum Amount.'
        : null;
    setState(() => error = issue);
    if (issue != null) return;
    Navigator.pop(context, <String, String>{
      if (anonymous.isNotEmpty) 'anonymous': anonymous,
      if (minimum.text.trim().isNotEmpty) 'minAmount': minimum.text.trim(),
      if (maximum.text.trim().isNotEmpty) 'maxAmount': maximum.text.trim(),
      if (from != null) 'fromDate': dateQuery(from!),
      if (to != null) 'toDate': dateQuery(to!),
    });
  }

  @override
  void dispose() {
    minimum.dispose();
    maximum.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Donation Filters',
    body: Form(
      key: form,
      child: PageScroll(
        footer: ActionFooter(
          button: FilledButton(
            onPressed: apply,
            child: const Text('Apply filters'),
          ),
        ),
        children: [
          DropdownButtonFormField<String>(
            initialValue: anonymous,
            decoration: const InputDecoration(labelText: 'Donor Visibility'),
            items: const [
              DropdownMenuItem(value: '', child: Text('All Donors')),
              DropdownMenuItem(value: 'true', child: Text('Anonymous Donors')),
              DropdownMenuItem(value: 'false', child: Text('Named Donors')),
            ],
            onChanged: (value) => setState(() => anonymous = value ?? ''),
          ),
          const SizedBox(height: 16),
          AppField(
            'Minimum Amount',
            minimum,
            suffixText: 'USD',
            requiredField: false,
            max: 19,
            validate: amountError,
            type: const TextInputType.numberWithOptions(decimal: true),
          ),
          AppField(
            'Maximum Amount',
            maximum,
            suffixText: 'USD',
            requiredField: false,
            max: 19,
            validate: amountError,
            type: const TextInputType.numberWithOptions(decimal: true),
          ),
          OutlinedButton.icon(
            onPressed: () => pickDate(true),
            icon: const Icon(Icons.calendar_today_outlined),
            label: Text(
              'From Date (UTC): ${from == null ? 'Any date' : dateQuery(from!)}',
            ),
          ),
          const SizedBox(height: 8),
          OutlinedButton.icon(
            onPressed: () => pickDate(false),
            icon: const Icon(Icons.calendar_today_outlined),
            label: Text(
              'To Date (UTC): ${to == null ? 'Any date' : dateQuery(to!)}',
            ),
          ),
          TextButton(
            onPressed: () => Navigator.pop(context, <String, String>{}),
            child: const Text('Reset filters'),
          ),
          if (error != null) PageMessage(error!),
        ],
      ),
    ),
  );
}
