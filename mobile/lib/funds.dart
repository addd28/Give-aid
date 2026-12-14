import 'package:flutter/material.dart';

import 'api.dart';
import 'ui.dart';

class FundsPage extends StatefulWidget {
  const FundsPage({super.key, required this.api, this.programmeId});
  final GiveAidApi api;
  final String? programmeId;
  @override
  State<FundsPage> createState() => _FundsPageState();
}

class _FundsPageState extends State<FundsPage> {
  int revision = 0;

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Use of Funds',
    actions: [
      IconButton(
        tooltip: 'Refresh report',
        icon: const Icon(Icons.refresh),
        onPressed: () => setState(() => revision++),
      ),
    ],
    body: AsyncContent<Json>(
      key: ValueKey(revision),
      load: () => widget.api.get(
        '/api/accountability/funds',
        query: {'programmeId': ?widget.programmeId},
      ),
      builder: (report) => FundReportContent(api: widget.api, report: report),
    ),
  );
}

class FundReportContent extends StatelessWidget {
  const FundReportContent({super.key, required this.api, required this.report});
  final GiveAidApi api;
  final Json report;

  @override
  Widget build(BuildContext context) {
    final budgetPlan = report.object('budgetPlan');
    if (budgetPlan.rows('items').isNotEmpty) {
      return PageScroll(
        children: [BudgetPlanTimelineSection(plan: budgetPlan)],
      );
    }
    final currency = report.str('currency', 'USD');
    // Publication and reconciliation are enforced by this campaign's report API.
    final events =
        report
            .rows('timeline')
            .where(
              (event) =>
                  event.str('kind') == 'Expense' ||
                  event.str('kind') == 'CampaignUpdate',
            )
            .toList()
          ..sort((a, b) {
            final oldest = DateTime.fromMillisecondsSinceEpoch(0, isUtc: true);
            final date = (DateTime.tryParse(b.str('occurredAtUtc')) ?? oldest)
                .compareTo(DateTime.tryParse(a.str('occurredAtUtc')) ?? oldest);
            return date != 0
                ? date
                : (int.tryParse(b.str('id')) ?? 0).compareTo(
                    int.tryParse(a.str('id')) ?? 0,
                  );
          });
    return PageScroll(
      children: [
        Text(
          'Follow the spending and the difference it makes.',
          style: Theme.of(context).textTheme.bodyLarge,
        ),
        const SizedBox(height: 16),
        Panel(
          child: LayoutBuilder(
            builder: (context, constraints) => Wrap(
              spacing: 16,
              runSpacing: 16,
              children: [
                for (final field in const {
                  'received': 'Amount Raised',
                  'spent': 'Published Expenses',
                  'remaining': 'Reported Balance',
                }.entries)
                  SizedBox(
                    width: constraints.maxWidth >= 450
                        ? (constraints.maxWidth - 32) / 3
                        : constraints.maxWidth,
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          field.value,
                          style: Theme.of(context).textTheme.labelLarge,
                        ),
                        const SizedBox(height: 4),
                        Text(
                          money(report.str(field.key), currency),
                          style: Theme.of(context).textTheme.titleLarge
                              ?.copyWith(color: teal),
                        ),
                      ],
                    ),
                  ),
              ],
            ),
          ),
        ),
        Text(
          '$currency${report.str('updatedAtUtc').isEmpty ? '' : ' · Updated ${dateLabel(report.str('updatedAtUtc'))}'}',
        ),
        if (report.flag('containsSandboxPayments'))
          const Padding(
            padding: EdgeInsets.only(top: 8),
            child: Text('This report includes PayPal Sandbox test payments.'),
          ),
        if (report.flag('feesIncomplete'))
          const Padding(
            padding: EdgeInsets.only(top: 8),
            child: Text(
              'The recorded balance may be higher until all payment fees are available.',
            ),
          ),
        const SizedBox(height: 8),
        ExpansionTile(
          tilePadding: EdgeInsets.zero,
          title: const Text('Financial details'),
          children: [
            _FinancialDetail(
              'Refunds',
              money(report.str('refunds', '0.00'), currency),
            ),
            _FinancialDetail(
              'Recorded Fees',
              report['fees'] == null
                  ? 'Pending confirmation'
                  : money(report.str('fees'), currency),
            ),
            if ((amountCents(report.str('transfers')) ?? BigInt.zero) !=
                BigInt.zero)
              _FinancialDetail(
                'Transfers to Organizations',
                money(report.str('transfers'), currency),
              ),
            if (report.str('source').isNotEmpty)
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 8),
                child: Text(report.str('source')),
              ),
            if (report.str('asOfUtc').isNotEmpty)
              Text(
                'Report as of ${dateLabel(report.str('asOfUtc'), time: true)}',
              ),
            const SizedBox(height: 12),
          ],
        ),
        const SectionTitle('Expenses & outcomes'),
        const Padding(
          padding: EdgeInsets.only(bottom: 16),
          child: Text('Newest first'),
        ),
        if (events.isEmpty) const PageMessage('No published activity yet'),
        for (var index = 0; index < events.length; index++)
          FundTimelineItem(
            api: api,
            event: events[index],
            last: index == events.length - 1,
          ),
      ],
    );
  }
}

class _FinancialDetail extends StatelessWidget {
  const _FinancialDetail(this.label, this.value);
  final String label;
  final String value;
  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 6),
    child: Row(
      children: [
        Expanded(child: Text(label)),
        const SizedBox(width: 12),
        Flexible(child: Text(value, textAlign: TextAlign.end)),
      ],
    ),
  );
}

class FundTimelineItem extends StatelessWidget {
  const FundTimelineItem({
    super.key,
    required this.api,
    required this.event,
    this.last = false,
  });
  final GiveAidApi api;
  final Json event;
  final bool last;

  @override
  Widget build(BuildContext context) {
    final expense = event.str('kind') == 'Expense';
    final receipt =
        expense &&
        event.flag('hasDocument') &&
        (int.tryParse(event.str('id')) ?? 0) > 0;
    final details = webUri(api.website, event.str('detailsUrl'));
    return IntrinsicHeight(
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SizedBox(
            width: 32,
            child: Column(
              children: [
                Container(
                  padding: const EdgeInsets.all(6),
                  decoration: const BoxDecoration(
                    color: mint,
                    shape: BoxShape.circle,
                  ),
                  child: Icon(
                    expense ? Icons.receipt_long_outlined : Icons.task_alt,
                    size: 18,
                    color: teal,
                  ),
                ),
                if (!last) Expanded(child: Container(width: 2, color: edge)),
              ],
            ),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Panel(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Wrap(
                    spacing: 8,
                    runSpacing: 4,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Text(dateLabel(event.str('occurredAtUtc'))),
                      StatusTag(expense ? 'Expense' : 'Outcome'),
                    ],
                  ),
                  const SizedBox(height: 10),
                  Text(
                    event.str('title'),
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  if (expense)
                    Padding(
                      padding: const EdgeInsets.only(top: 6),
                      child: Text(
                        money(
                          event.str('amount'),
                          event.str('currency', 'USD'),
                        ),
                        style: Theme.of(context).textTheme.titleLarge
                            ?.copyWith(color: teal),
                      ),
                    ),
                  if (event.str('description').isNotEmpty)
                    Padding(
                      padding: const EdgeInsets.only(top: 8),
                      child: Text(event.str('description')),
                    ),
                  if (event.str('outcome').isNotEmpty)
                    Padding(
                      padding: const EdgeInsets.only(top: 8),
                      child: Text(event.str('outcome')),
                    ),
                  if (!expense)
                    for (final photo in event.rows('photos'))
                      if (webUri(api.base, photo.str('imageUrl')) != null)
                        Padding(
                          padding: const EdgeInsets.only(top: 12),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Semantics(
                                label: photo.str('caption', event.str('title')),
                                image: true,
                                child: InkWell(
                                  onTap: () => openExternal(
                                    context,
                                    webUri(api.base, photo.str('imageUrl')),
                                  ),
                                  child: ClipRRect(
                                    borderRadius: BorderRadius.circular(12),
                                    child: Cover(
                                      photo.str('imageUrl'),
                                      api.base,
                                      height: 156,
                                    ),
                                  ),
                                ),
                              ),
                              if (photo.str('caption').isNotEmpty)
                                Padding(
                                  padding: const EdgeInsets.only(top: 5),
                                  child: Text(
                                    photo.str('caption'),
                                    style: Theme.of(context)
                                        .textTheme
                                        .bodySmall,
                                  ),
                                ),
                            ],
                          ),
                        ),
                  if (event.str('reportedBy').isNotEmpty)
                    Padding(
                      padding: const EdgeInsets.only(top: 12),
                      child: Text(
                        'Reported by ${event.str('reportedBy')}',
                        style: Theme.of(context).textTheme.bodySmall,
                      ),
                    ),
                  if (receipt)
                    TextButton.icon(
                      onPressed: () => openExternal(
                        context,
                        api.apiUri(
                          '/api/accountability/documents/${event.str('id')}',
                        ),
                      ),
                      icon: const Icon(Icons.open_in_new, size: 16),
                      label: const Text('View receipt'),
                    ),
                  if (!expense && details != null)
                    TextButton.icon(
                      onPressed: () => openExternal(context, details),
                      icon: const Icon(Icons.arrow_forward, size: 16),
                      label: const Text('Read details'),
                    ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

const _budgetSegmentColors = <Color>[
  Color(0xFF2D5F4E),
  Color(0xFFD97757),
  Color(0xFFC99738),
  Color(0xFF4A8B7C),
  Color(0xFF6E7F74),
  Color(0xFFB8725A),
];

Color _budgetColor(int index) =>
    _budgetSegmentColors[index % _budgetSegmentColors.length];

String _formatPct(double pct) {
  final rounded = (pct * 100).round() / 100;
  return rounded == rounded.roundToDouble()
      ? '${rounded.round()}%'
      : '${rounded.toStringAsFixed(1)}%';
}

class BudgetPlanTimelineSection extends StatelessWidget {
  const BudgetPlanTimelineSection({super.key, required this.plan});

  final Json plan;

  @override
  Widget build(BuildContext context) {
    final currency = plan.str('currency', 'USD');
    final items = plan.rows('items');
    if (items.isEmpty) return const SizedBox.shrink();

    final summary = plan.str('summary');
    final totalBudget = plan.str('totalBudget', '0.00');
    double totalPct = 0;
    for (final item in items) {
      totalPct += double.tryParse(item.str('percentage')) ?? 0;
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(20),
            border: Border.all(color: edge),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                padding: const EdgeInsets.symmetric(
                  horizontal: 10,
                  vertical: 5,
                ),
                decoration: BoxDecoration(
                  color: mint,
                  borderRadius: BorderRadius.circular(999),
                ),
                child: const Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(Icons.auto_awesome_rounded, size: 13, color: teal),
                    SizedBox(width: 5),
                    Flexible(
                      child: Text(
                        'Planned Allocation · Estimate',
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: TextStyle(
                          fontSize: 11.5,
                          fontWeight: FontWeight.w700,
                          color: teal,
                        ),
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 10),
              Text(
                summary.isNotEmpty
                    ? summary
                    : 'Estimated allocation plan showing how campaign funds are intended to be used.',
                style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                  color: muted,
                  height: 1.45,
                ),
              ),
              const SizedBox(height: 14),
              Container(
                padding: const EdgeInsets.symmetric(
                  horizontal: 14,
                  vertical: 12,
                ),
                decoration: BoxDecoration(
                  color: const Color(0xFFFAF7F0),
                  borderRadius: BorderRadius.circular(14),
                  border: Border.all(color: edge),
                ),
                child: Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text(
                            'PLANNED BUDGET',
                            style: TextStyle(
                              fontSize: 10.5,
                              fontWeight: FontWeight.w700,
                              letterSpacing: 0.6,
                              color: muted,
                            ),
                          ),
                          const SizedBox(height: 3),
                          Text(
                            money(totalBudget, currency),
                            style: Theme.of(context).textTheme.titleLarge
                                ?.copyWith(
                                  color: teal,
                                  fontWeight: FontWeight.w800,
                                ),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(width: 8),
                    Column(
                      crossAxisAlignment: CrossAxisAlignment.end,
                      children: [
                        Text(
                          _formatPct(totalPct),
                          style: const TextStyle(
                            fontSize: 15,
                            fontWeight: FontWeight.w800,
                            color: navy,
                          ),
                        ),
                        Text(
                          '${items.length} ${items.length == 1 ? 'stage' : 'stages'}',
                          style: const TextStyle(fontSize: 12, color: muted),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 14),
              ClipRRect(
                borderRadius: BorderRadius.circular(999),
                child: Container(
                  height: 11,
                  color: const Color(0xFFEAE4D9),
                  padding: const EdgeInsets.all(1.5),
                  child: Row(
                    children: [
                      for (var i = 0; i < items.length; i++)
                        if ((double.tryParse(items[i].str('percentage')) ?? 0) >
                            0)
                          Expanded(
                            flex: ((double.tryParse(
                                      items[i].str('percentage'),
                                    ) ??
                                    0) *
                                10).round().clamp(1, 1000),
                            child: Container(
                              margin: EdgeInsets.only(
                                right: i < items.length - 1 ? 2 : 0,
                              ),
                              decoration: BoxDecoration(
                                color: _budgetColor(i),
                                borderRadius: BorderRadius.circular(999),
                              ),
                            ),
                          ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 12),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  for (var i = 0; i < items.length; i++)
                    Container(
                      padding: const EdgeInsets.symmetric(
                        horizontal: 10,
                        vertical: 5,
                      ),
                      decoration: BoxDecoration(
                        color: const Color(0xFFFAF7F0),
                        borderRadius: BorderRadius.circular(999),
                        border: Border.all(color: edge),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Container(
                            width: 8,
                            height: 8,
                            decoration: BoxDecoration(
                              color: _budgetColor(i),
                              shape: BoxShape.circle,
                            ),
                          ),
                          const SizedBox(width: 6),
                          Text(
                            _formatPct(
                              double.tryParse(items[i].str('percentage')) ?? 0,
                            ),
                            style: const TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.w800,
                              color: navy,
                            ),
                          ),
                          const SizedBox(width: 5),
                          Flexible(
                            child: Text(
                              items[i].str('title'),
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(
                                fontSize: 12,
                                color: muted,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                ],
              ),
            ],
          ),
        ),
        const SizedBox(height: 20),
        Row(
          children: [
            const Icon(Icons.pie_chart_outline_rounded, size: 18, color: teal),
            const SizedBox(width: 7),
            Expanded(
              child: Text(
                'Allocation Timeline',
                style: Theme.of(context).textTheme.titleMedium?.copyWith(
                  color: navy,
                  fontWeight: FontWeight.w700,
                ),
              ),
            ),
            const Text(
              'Estimated plan',
              style: TextStyle(fontSize: 12, color: muted),
            ),
          ],
        ),
        const SizedBox(height: 12),
        for (var i = 0; i < items.length; i++)
          _BudgetTimelineStepCard(
            index: i,
            item: items[i],
            currency: currency,
            last: i == items.length - 1,
          ),
      ],
    );
  }
}

class _BudgetTimelineStepCard extends StatelessWidget {
  const _BudgetTimelineStepCard({
    required this.index,
    required this.item,
    required this.currency,
    required this.last,
  });

  final int index;
  final Json item;
  final String currency;
  final bool last;

  @override
  Widget build(BuildContext context) {
    final accent = _budgetColor(index);
    final pct = (double.tryParse(item.str('percentage')) ?? 0).clamp(0.0, 100.0);
    final phase = item.str('phase');
    final desc = item.str('description');

    return IntrinsicHeight(
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SizedBox(
            width: 34,
            child: Column(
              children: [
                Container(
                  width: 32,
                  height: 32,
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: accent,
                    shape: BoxShape.circle,
                  ),
                  child: Text(
                    '${index + 1}'.padLeft(2, '0'),
                    style: const TextStyle(
                      color: Colors.white,
                      fontSize: 11.5,
                      fontWeight: FontWeight.w800,
                    ),
                  ),
                ),
                if (!last)
                  Expanded(
                    child: Container(
                      width: 2,
                      margin: const EdgeInsets.symmetric(vertical: 4),
                      color: edge,
                    ),
                  ),
              ],
            ),
          ),
          const SizedBox(width: 11),
          Expanded(
            child: Padding(
              padding: EdgeInsets.only(bottom: last ? 0 : 12),
              child: Container(
                padding: const EdgeInsets.all(14),
                decoration: BoxDecoration(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(16),
                  border: Border.all(color: edge),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (phase.isNotEmpty) ...[
                      Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 8,
                          vertical: 3,
                        ),
                        decoration: BoxDecoration(
                          color: const Color(0xFFF3EFE6),
                          borderRadius: BorderRadius.circular(999),
                        ),
                        child: Text(
                          phase,
                          style: const TextStyle(
                            fontSize: 11,
                            fontWeight: FontWeight.w700,
                            color: muted,
                          ),
                        ),
                      ),
                      const SizedBox(height: 6),
                    ],
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(
                          child: Text(
                            item.str('title'),
                            style: Theme.of(context).textTheme.titleMedium
                                ?.copyWith(
                                  color: navy,
                                  fontSize: 15,
                                  height: 1.25,
                                ),
                          ),
                        ),
                        const SizedBox(width: 8),
                        Container(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 8,
                            vertical: 3,
                          ),
                          decoration: BoxDecoration(
                            color: accent.withValues(alpha: 0.14),
                            borderRadius: BorderRadius.circular(999),
                          ),
                          child: Text(
                            _formatPct(pct),
                            style: TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.w800,
                              color: accent,
                            ),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 5),
                    Text(
                      money(item.str('amount', '0.00'), currency),
                      style: TextStyle(
                        fontSize: 16,
                        fontWeight: FontWeight.w800,
                        color: accent,
                      ),
                    ),
                    const SizedBox(height: 9),
                    ClipRRect(
                      borderRadius: BorderRadius.circular(999),
                      child: SizedBox(
                        height: 6,
                        child: DecoratedBox(
                          decoration: const BoxDecoration(
                            color: Color(0xFFEFEAE0),
                          ),
                          child: TweenAnimationBuilder<double>(
                            tween: Tween(begin: 0, end: pct / 100),
                            duration: const Duration(milliseconds: 520),
                            curve: Curves.easeOutCubic,
                            builder: (context, value, _) => Align(
                              alignment: Alignment.centerLeft,
                              child: FractionallySizedBox(
                                widthFactor: value > 0
                                    ? value.clamp(0.04, 1.0)
                                    : 0,
                                heightFactor: 1,
                                child: DecoratedBox(
                                  decoration: BoxDecoration(
                                    color: accent,
                                    borderRadius: BorderRadius.circular(999),
                                  ),
                                ),
                              ),
                            ),
                          ),
                        ),
                      ),
                    ),
                    if (desc.isNotEmpty) ...[
                      const SizedBox(height: 9),
                      Text(
                        desc,
                        style: const TextStyle(
                          fontSize: 13,
                          color: muted,
                          height: 1.45,
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
