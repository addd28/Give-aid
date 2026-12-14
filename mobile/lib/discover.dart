import 'package:flutter/material.dart';

import 'account.dart';
import 'api.dart';
import 'donation_history.dart';
import 'donations.dart';
import 'funds.dart';
import 'ui.dart';
import 'volunteer.dart';

export 'funds.dart';

class CampaignList extends StatefulWidget {
  const CampaignList({
    super.key,
    required this.api,
    this.activities = false,
    this.initialCauseId,
    this.initialCauseName,
    this.initialNgoId,
    this.initialStatus,
    this.initialSort,
    this.acceptsDonations = false,
    this.autofocusSearch = false,
  });
  final GiveAidApi api;
  final bool activities;
  final String? initialCauseId;
  final String? initialCauseName;
  final String? initialNgoId;
  final String? initialStatus;
  final String? initialSort;
  final bool acceptsDonations;
  final bool autofocusSearch;
  @override
  State<CampaignList> createState() => _CampaignListState();
}

class _CampaignListState extends State<CampaignList> {
  static const sorts = {
    'soonest': 'Activity date',
    'newest': 'Recently added',
    'ending-soon': 'Fundraising ending soon',
    'most-funded': 'Most raised',
  };
  final search = TextEditingController();
  String get defaultStatus => widget.activities ? 'Upcoming' : '';
  String get defaultSort =>
      widget.initialSort ?? (widget.activities ? 'soonest' : 'newest');
  late String status = widget.initialStatus ?? defaultStatus;
  late String sort = defaultSort;
  late String? causeId = widget.initialCauseId;
  String term = '';

  void filter([VoidCallback? update]) {
    FocusScope.of(context).unfocus();
    setState(() {
      update?.call();
      term = search.text.trim();
    });
  }

  @override
  void dispose() {
    search.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => ResultList(
    queryKey: (term, status, sort, causeId),
    empty: widget.activities
        ? 'No activities found. Try a different search or status.'
        : 'No campaigns found. Try a different search or reset your filters.',
    countLabel: (count) => widget.activities
        ? '$count ${count == 1 ? 'activity' : 'activities'}'
        : '$count ${count == 1 ? 'campaign' : 'campaigns'}',
    load: (page, _) => widget.api.get(
      '/api/programmes',
      query: {
        'page': '$page',
        'pageSize': '12',
        'sort': sort,
        if (term.isNotEmpty) 'search': term,
        if (status.isNotEmpty) 'status': status,
        'causeId': ?causeId,
        'ngoId': ?widget.initialNgoId,
        if (widget.acceptsDonations) 'acceptsDonations': 'true',
      },
    ),
    header: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        ValueListenableBuilder<TextEditingValue>(
          valueListenable: search,
          builder: (context, value, _) => TextField(
            controller: search,
            autofocus: widget.autofocusSearch,
            maxLength: 100,
            textInputAction: TextInputAction.search,
            onSubmitted: (_) => filter(),
            decoration: InputDecoration(
              labelText: widget.activities
                  ? 'Search activities'
                  : 'Search campaigns',
              counterText: '',
              suffixIcon: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  if (value.text.isNotEmpty)
                    IconButton(
                      tooltip: 'Clear search',
                      icon: const Icon(Icons.close_rounded),
                      onPressed: () => filter(search.clear),
                    ),
                  IconButton(
                    tooltip: 'Search',
                    icon: const Icon(Icons.search_rounded),
                    onPressed: filter,
                  ),
                ],
              ),
            ),
          ),
        ),
        const SizedBox(height: 12),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final value in [
              if (!widget.activities) '',
              'Upcoming',
              'Ongoing',
              if (!widget.activities) 'Completed',
            ])
              ChoiceChip(
                label: Text(value.isEmpty ? 'All' : statusLabel(value)),
                selected: status == value,
                showCheckmark: false,
                selectedColor: teal,
                backgroundColor: Colors.white,
                side: BorderSide(color: status == value ? teal : edge),
                shape: const StadiumBorder(),
                labelStyle: TextStyle(
                  fontSize: 12.5,
                  fontWeight: FontWeight.w600,
                  color: status == value ? const Color(0xFFFAF7F0) : ink,
                ),
                visualDensity: VisualDensity.compact,
                materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
                onSelected: (_) => filter(() => status = value),
              ),
            if (causeId != null)
              InputChip(
                label: Text(widget.initialCauseName ?? 'Selected cause'),
                backgroundColor: mint,
                side: const BorderSide(color: teal),
                shape: const StadiumBorder(),
                labelStyle: const TextStyle(
                  fontSize: 12.5,
                  fontWeight: FontWeight.w600,
                  color: navy,
                ),
                deleteIconColor: navy,
                deleteButtonTooltipMessage: 'Clear cause filter',
                materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
                onDeleted: () => filter(() => causeId = null),
              ),
          ],
        ),
        const SizedBox(height: 10),
        Wrap(
          spacing: 8,
          runSpacing: 6,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            if (!widget.activities)
              PopupMenuButton<String>(
                tooltip: 'Sort campaigns',
                initialValue: sort,
                onSelected: (value) => filter(() => sort = value),
                itemBuilder: (_) => [
                  for (final entry in sorts.entries)
                    PopupMenuItem(value: entry.key, child: Text(entry.value)),
                ],
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: edge),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(
                      vertical: 8,
                      horizontal: 12,
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.sort_rounded, color: teal, size: 17),
                        const SizedBox(width: 7),
                        Flexible(
                          child: Text(
                            sorts[sort] ?? sorts['newest']!,
                            style: const TextStyle(
                              fontSize: 13,
                              fontWeight: FontWeight.w600,
                              color: navy,
                            ),
                          ),
                        ),
                        const SizedBox(width: 2),
                        const Icon(
                          Icons.keyboard_arrow_down_rounded,
                          size: 18,
                          color: muted,
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            if (term.isNotEmpty ||
                causeId != null ||
                status != defaultStatus ||
                sort != defaultSort)
              TextButton.icon(
                onPressed: () => filter(() {
                  search.clear();
                  causeId = null;
                  status = defaultStatus;
                  sort = defaultSort;
                }),
                icon: const Icon(Icons.restart_alt_rounded, size: 16),
                label: const Text('Reset filters'),
                style: TextButton.styleFrom(
                  foregroundColor: teal,
                  visualDensity: VisualDensity.compact,
                ),
              ),
          ],
        ),
        const SizedBox(height: 8),
      ],
    ),
    row: (_, row) => widget.activities
        ? CampaignCard(api: widget.api, row: row)
        : CampaignRow(api: widget.api, campaign: row),
  );
}

const _lightClay = Color(0xFFF6E7DF);

IconData _causeIcon(String name) {
  final lower = name.toLowerCase();
  if (lower.contains('child')) return Icons.child_care_outlined;
  if (lower.contains('disab')) return Icons.accessible_forward_rounded;
  if (lower.contains('educat') || lower.contains('school')) {
    return Icons.school_outlined;
  }
  if (lower.contains('old') || lower.contains('elder')) {
    return Icons.elderly_outlined;
  }
  if (lower.contains('employ') || lower.contains('work')) {
    return Icons.work_outline_rounded;
  }
  if (lower.contains('environ') || lower.contains('green')) {
    return Icons.eco_outlined;
  }
  if (lower.contains('health') || lower.contains('med')) {
    return Icons.medical_services_outlined;
  }
  if (lower.contains('women')) return Icons.diversity_1_outlined;
  if (lower.contains('youth')) return Icons.groups_outlined;
  return Icons.favorite_outline_rounded;
}

class GivingPage extends StatelessWidget {
  const GivingPage({super.key, required this.api});
  final GiveAidApi api;
  // Temporarily hide the tracking shortcut from the Give tab.
  static const _showDonationTracking = false;

  void browse(
    BuildContext context, {
    Json? cause,
    bool featured = false,
    bool search = false,
  }) {
    showPage(
      context,
      AppPage(
        title: featured ? 'Featured campaigns' : 'Find campaigns',
        body: CampaignList(
          api: api,
          initialCauseId: cause?.str('id'),
          initialCauseName: cause?.str('name'),
          initialSort: featured ? 'most-funded' : null,
          acceptsDonations: featured,
          autofocusSearch: search,
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) => PageScroll(
    children: [
      FilledButton.icon(
        onPressed: () => showPage(context, DonationStart(api: api)),
        icon: const Icon(Icons.volunteer_activism_outlined, size: 18),
        label: const Text('Donate to Give-AID'),
        style: FilledButton.styleFrom(
          minimumSize: const Size.fromHeight(46),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(14),
          ),
          textStyle: const TextStyle(
            fontSize: 14,
            fontWeight: FontWeight.w700,
          ),
        ),
      ),
      if (_showDonationTracking) ...[
        const SizedBox(height: 12),
        LinkTile(
          icon: Icons.receipt_long_outlined,
          title: 'Track a donation',
          onTap: () => showPage(
            context,
            api.signedIn ? DonationList(api: api) : GuestLookup(api: api),
          ),
        ),
      ],
      SectionTitle(
        'Featured campaigns',
        action: 'View all',
        onAction: () => browse(context, featured: true),
      ),
      AsyncContent<Json>(
        load: () => api.get(
          '/api/programmes',
          query: {
            'pageSize': '5',
            'acceptsDonations': 'true',
            'sort': 'most-funded',
          },
        ),
        builder: (data) =>
            FeaturedCampaignShelf(api: api, campaigns: data.rows('items')),
      ),
      const SizedBox(height: 12),
      const SectionTitle('Give by cause'),
      AsyncContent<Json>(
        load: () => api.get('/api/causes', query: {'pageSize': '12'}),
        builder: (data) {
          final causes = data.rows('items');
          if (causes.isEmpty) {
            return const PageMessage('No causes have been published.');
          }
          return LayoutBuilder(
            builder: (context, constraints) {
              const gap = 8.0;
              final tileWidth = (constraints.maxWidth - gap) / 2;
              return Wrap(
                spacing: gap,
                runSpacing: gap,
                children: [
                  for (final cause in causes)
                    SizedBox(
                      width: tileWidth,
                      child: ActionChip(
                        avatar: Icon(
                          _causeIcon(cause.str('name')),
                          color: teal,
                          size: 16,
                        ),
                        label: SizedBox(
                          width: double.infinity,
                          child: Text(
                            cause.str('name'),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                          ),
                        ),
                        backgroundColor: Colors.white,
                        side: const BorderSide(color: edge),
                        shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(13),
                        ),
                        padding: const EdgeInsets.symmetric(
                          horizontal: 8,
                          vertical: 8,
                        ),
                        labelPadding: const EdgeInsets.only(left: 4, right: 2),
                        labelStyle: const TextStyle(
                          fontSize: 12.5,
                          fontWeight: FontWeight.w600,
                          color: navy,
                        ),
                        materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
                        onPressed: () => browse(context, cause: cause),
                      ),
                    ),
                ],
              );
            },
          );
        },
      ),
      const SizedBox(height: 12),
      SectionTitle(
        'Recently added',
        action: 'View all',
        onAction: () => browse(context),
      ),
      AsyncContent<Json>(
        load: () => api.get(
          '/api/programmes',
          query: {'pageSize': '5', 'sort': 'newest'},
        ),
        builder: (data) => Column(
          children: [
            if (data.rows('items').isEmpty)
              const PageMessage('No campaigns have been published.'),
            for (final campaign in data.rows('items'))
              CampaignRow(api: api, campaign: campaign),
          ],
        ),
      ),
      const SizedBox(height: 8),
    ],
  );
}

class FeaturedCampaignShelf extends StatelessWidget {
  const FeaturedCampaignShelf({
    super.key,
    required this.api,
    required this.campaigns,
  });
  final GiveAidApi api;
  final List<Json> campaigns;

  @override
  Widget build(BuildContext context) {
    if (campaigns.isEmpty) {
      return const PageMessage('No featured campaigns are available.');
    }
    return LayoutBuilder(
      builder: (context, constraints) {
        final width = (constraints.maxWidth * (campaigns.length == 1 ? 1 : .86))
            .clamp(0.0, 400.0)
            .toDouble();
        final scale = MediaQuery.textScalerOf(context);
        return SizedBox(
          height: 204 + 40 + scale.scale(74),
          child: ListView.separated(
            scrollDirection: Axis.horizontal,
            itemCount: campaigns.length,
            separatorBuilder: (_, _) => const SizedBox(width: 12),
            itemBuilder: (context, index) {
              final row = campaigns[index];
              return SizedBox(
                width: width,
                child: _FeaturedCampaign(api: api, campaign: row),
              );
            },
          ),
        );
      },
    );
  }
}

class _FeaturedCampaign extends StatelessWidget {
  const _FeaturedCampaign({required this.api, required this.campaign});
  final GiveAidApi api;
  final Json campaign;

  @override
  Widget build(BuildContext context) {
    final currency = campaign.str('currency', 'USD');
    final targetRaw = campaign.str('targetAmount');
    final count = int.tryParse(campaign.str('successfulDonationCount'));
    final goalText = targetRaw.isNotEmpty
        ? 'Goal ${money(targetRaw, currency)}'
        : null;
    final metaLine = [
      if (count != null) '$count ${count == 1 ? 'donation' : 'donations'}',
      ?goalText,
    ].join(' · ');

    return Card(
      margin: EdgeInsets.zero,
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => showPage(
          context,
          CampaignDetail(api: api, slug: campaign.str('slug')),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Stack(
              children: [
                Cover(campaign.str('coverImageUrl'), api.base, height: 204),
                if (campaign.str('causeName').isNotEmpty)
                  Positioned(
                    top: 12,
                    left: 12,
                    right: 12,
                    child: Align(
                      alignment: Alignment.topLeft,
                      child: DecoratedBox(
                        decoration: BoxDecoration(
                          color: const Color(0xF2FFFDF9),
                          borderRadius: BorderRadius.circular(999),
                        ),
                        child: Padding(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 11,
                            vertical: 5,
                          ),
                          child: Text(
                            campaign.str('causeName'),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(
                              color: navy,
                              fontSize: 11.5,
                              fontWeight: FontWeight.w700,
                            ),
                          ),
                        ),
                      ),
                    ),
                  ),
                // Web-style frosted glass fundraising progress pill overlay
                Positioned(
                  left: 10,
                  right: 10,
                  bottom: 10,
                  child: _FundingOverlayPill(
                    campaign: campaign,
                    onDonateTap: campaign.flag('acceptsDonations')
                        ? () => showPage(
                            context,
                            DonationStart(api: api, programme: campaign),
                          )
                        : null,
                  ),
                ),
              ],
            ),
            Expanded(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(14, 12, 14, 12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      campaign.str('title'),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.titleMedium?.copyWith(
                        color: navy,
                        fontSize: 16,
                        height: 1.25,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Row(
                      children: [
                        const Icon(
                          Icons.apartment_rounded,
                          size: 13,
                          color: muted,
                        ),
                        const SizedBox(width: 5),
                        Expanded(
                          child: Text(
                            campaign.str('ngoName'),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(color: muted),
                          ),
                        ),
                      ],
                    ),
                    const Spacer(),
                    if (metaLine.isNotEmpty)
                      Row(
                        children: [
                          Expanded(
                            child: Text(
                              metaLine,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(
                                fontSize: 12,
                                color: muted,
                                fontWeight: FontWeight.w500,
                              ),
                            ),
                          ),
                          const Text(
                            'View →',
                            style: TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.w700,
                              color: teal,
                            ),
                          ),
                        ],
                      ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _FundingOverlayPill extends StatelessWidget {
  const _FundingOverlayPill({required this.campaign, this.onDonateTap});
  final Json campaign;
  final VoidCallback? onDonateTap;

  @override
  Widget build(BuildContext context) {
    final currency = campaign.str('currency', 'USD');
    final raisedStr = campaign.str('raisedAmount');
    final raised = double.tryParse(raisedStr);
    final target = double.tryParse(campaign.str('targetAmount'));
    final progress = raised != null && target != null && target > 0
        ? (raised / target).clamp(0.0, 1.0).toDouble()
        : null;
    final percentText = progress == null
        ? null
        : progress >= 1
        ? '100%'
        : progress > 0 && progress < .01
        ? '<1%'
        : '${(progress * 100).round()}%';

    return DecoratedBox(
      decoration: BoxDecoration(
        gradient: const LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [Color(0xE31C352B), Color(0xEB13261F)],
        ),
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: const Color(0x47FFFFFF)),
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(14, 6, 6, 6),
        child: Row(
          children: [
            Expanded(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          raised != null
                              ? '${money(raisedStr, currency)} raised'
                              : 'Open campaign',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            color: Colors.white,
                            fontSize: 12,
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                      ),
                      if (percentText != null) ...[
                        const SizedBox(width: 6),
                        Text(
                          percentText,
                          style: const TextStyle(
                            color: peach,
                            fontSize: 11.5,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                      ],
                    ],
                  ),
                  if (progress != null) ...[
                    const SizedBox(height: 5),
                    _AnimatedDonateBar(
                      progress: progress,
                      trackColor: const Color(0x55FFFFFF),
                      fillColor: peach,
                      height: 5,
                    ),
                  ],
                ],
              ),
            ),
            const SizedBox(width: 10),
            TweenAnimationBuilder<double>(
              tween: Tween(begin: 0.84, end: 1.0),
              duration: const Duration(milliseconds: 520),
              curve: Curves.easeOutBack,
              builder: (context, scale, child) =>
                  Transform.scale(scale: scale, child: child),
              child: Material(
                color: const Color(0xFFFFFDF9),
                shape: const CircleBorder(),
                clipBehavior: Clip.antiAlias,
                child: InkWell(
                  onTap: onDonateTap,
                  child: const SizedBox(
                    width: 40,
                    height: 40,
                    child: Icon(
                      Icons.volunteer_activism_rounded,
                      color: teal,
                      size: 21,
                    ),
                  ),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _AnimatedDonateBar extends StatelessWidget {
  const _AnimatedDonateBar({
    required this.progress,
    required this.trackColor,
    required this.fillColor,
    this.height = 6,
  });

  final double progress;
  final Color trackColor;
  final Color fillColor;
  final double height;

  @override
  Widget build(BuildContext context) {
    final target = progress.clamp(0.0, 1.0);
    return Semantics(
      label: 'Fundraising progress',
      value: '${(target * 100).round()}%',
      child: ClipRRect(
        borderRadius: BorderRadius.circular(999),
        child: SizedBox(
          height: height,
          child: DecoratedBox(
            decoration: BoxDecoration(color: trackColor),
            child: TweenAnimationBuilder<double>(
              tween: Tween(begin: 0, end: target),
              duration: const Duration(milliseconds: 650),
              curve: Curves.easeOutCubic,
              builder: (context, value, _) => Align(
                alignment: Alignment.centerLeft,
                child: FractionallySizedBox(
                  widthFactor: value > 0 ? value.clamp(0.04, 1.0) : 0,
                  heightFactor: 1,
                  child: DecoratedBox(
                    decoration: BoxDecoration(
                      borderRadius: BorderRadius.circular(999),
                      gradient: LinearGradient(
                        colors: [fillColor, Color.lerp(fillColor, Colors.white, 0.22)!],
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class CampaignRow extends StatelessWidget {
  const CampaignRow({super.key, required this.api, required this.campaign});
  final GiveAidApi api;
  final Json campaign;

  @override
  Widget build(BuildContext context) {
    final currency = campaign.str('currency', 'USD');
    final targetRaw = campaign.str('targetAmount');
    final count = int.tryParse(campaign.str('successfulDonationCount'));
    final statusText = campaign.str('status').isNotEmpty
        ? statusLabel(campaign.str('status'))
        : '';
    final causeName = campaign.str('causeName');
    final goalText = targetRaw.isNotEmpty
        ? 'Goal ${money(targetRaw, currency)}'
        : null;
    final metaLine = [
      if (count != null) '$count ${count == 1 ? 'donation' : 'donations'}',
      ?goalText,
    ].join(' · ');

    return Card(
      margin: const EdgeInsets.only(bottom: 14),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => showPage(
          context,
          CampaignDetail(api: api, slug: campaign.str('slug')),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Stack(
              children: [
                Cover(campaign.str('coverImageUrl'), api.base, height: 182),
                if (causeName.isNotEmpty || statusText.isNotEmpty)
                  Positioned(
                    top: 12,
                    left: 12,
                    right: 12,
                    child: Row(
                      children: [
                        if (causeName.isNotEmpty)
                          Flexible(
                            child: DecoratedBox(
                              decoration: BoxDecoration(
                                color: const Color(0xF2FFFDF9),
                                borderRadius: BorderRadius.circular(999),
                              ),
                              child: Padding(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 10,
                                  vertical: 5,
                                ),
                                child: Text(
                                  causeName,
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(
                                    color: navy,
                                    fontSize: 11.5,
                                    fontWeight: FontWeight.w700,
                                  ),
                                ),
                              ),
                            ),
                          ),
                        const Spacer(),
                        if (statusText.isNotEmpty)
                          DecoratedBox(
                            decoration: BoxDecoration(
                              color: const Color(0xCC1D3A31),
                              borderRadius: BorderRadius.circular(999),
                            ),
                            child: Padding(
                              padding: const EdgeInsets.symmetric(
                                horizontal: 10,
                                vertical: 5,
                              ),
                              child: Text(
                                statusText,
                                style: const TextStyle(
                                  color: Color(0xFFFAF7F0),
                                  fontSize: 11,
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                            ),
                          ),
                      ],
                    ),
                  ),
                Positioned(
                  left: 10,
                  right: 10,
                  bottom: 10,
                  child: _FundingOverlayPill(
                    campaign: campaign,
                    onDonateTap: campaign.flag('acceptsDonations')
                        ? () => showPage(
                            context,
                            DonationStart(api: api, programme: campaign),
                          )
                        : null,
                  ),
                ),
              ],
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(15, 13, 15, 14),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    campaign.str('title'),
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      color: navy,
                      fontSize: 16.5,
                      height: 1.25,
                    ),
                  ),
                  if (campaign.str('ngoName').isNotEmpty) ...[
                    const SizedBox(height: 5),
                    Row(
                      children: [
                        const Icon(
                          Icons.apartment_rounded,
                          size: 13.5,
                          color: muted,
                        ),
                        const SizedBox(width: 5),
                        Expanded(
                          child: Text(
                            campaign.str('ngoName'),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodySmall
                                ?.copyWith(color: muted),
                          ),
                        ),
                      ],
                    ),
                  ],
                  if (metaLine.isNotEmpty) ...[
                    const SizedBox(height: 10),
                    const Divider(height: 1, color: edge),
                    const SizedBox(height: 9),
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            metaLine,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(
                              fontSize: 12,
                              color: muted,
                              fontWeight: FontWeight.w500,
                            ),
                          ),
                        ),
                        const SizedBox(width: 8),
                        const Text(
                          'View campaign →',
                          style: TextStyle(
                            fontSize: 12.5,
                            fontWeight: FontWeight.w700,
                            color: teal,
                          ),
                        ),
                      ],
                    ),
                  ],
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class CampaignCard extends StatelessWidget {
  const CampaignCard({super.key, required this.api, required this.row});
  final GiveAidApi api;
  final Json row;
  @override
  Widget build(BuildContext context) {
    final start = dateLabel(row.str('startsAtUtc'));
    final end = dateLabel(row.str('endsAtUtc'));
    final dates = [
      start,
      if (start != end) end,
    ].where((date) => date.isNotEmpty).join(' – ');
    return Card(
      clipBehavior: Clip.antiAlias,
      margin: const EdgeInsets.only(bottom: 14),
      child: InkWell(
        onTap: () =>
            showPage(context, CampaignDetail(api: api, slug: row.str('slug'))),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Cover(row.str('coverImageUrl'), api.base, height: 134),
            Padding(
              padding: const EdgeInsets.all(15),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  StatusTag(_activityStatus(row)),
                  const SizedBox(height: 8),
                  Text(
                    row.str('title'),
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  const SizedBox(height: 4),
                  Text(row.str('ngoName')),
                  if (dates.isNotEmpty)
                    Padding(
                      padding: const EdgeInsets.only(top: 8),
                      child: Text(
                        dates,
                        style: Theme.of(context).textTheme.bodySmall
                            ?.copyWith(color: terracotta),
                      ),
                    ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

String _activityStatus(Json row) {
  final status = row.str('status');
  final now = DateTime.now();
  if (status == 'Upcoming' || status == 'Ongoing') {
    if (DateTime.tryParse(row.str('endsAtUtc'))?.isBefore(now) == true) {
      return 'Activity ended';
    }
    if (status == 'Upcoming' &&
        DateTime.tryParse(row.str('startsAtUtc'))?.isBefore(now) == true) {
      return 'Started';
    }
  }
  return statusLabel(status);
}

class CampaignDetail extends StatelessWidget {
  const CampaignDetail({super.key, required this.api, required this.slug});
  final GiveAidApi api;
  final String slug;
  @override
  Widget build(BuildContext context) {
    final path = '/programmes/${Uri.encodeComponent(slug)}';
    return AppPage(
      title: 'Campaign',
      actions: [
        IconButton(
          tooltip: 'Share campaign',
          icon: const Icon(Icons.share_outlined),
          onPressed: () => shareLink(
            context,
            api.website.resolve(path),
            'GIVE-AID campaign',
          ),
        ),
      ],
      body: AsyncContent<Json>(
        load: () => api.get('/api$path'),
        builder: (row) => CampaignContent(api: api, row: row, path: path),
      ),
    );
  }
}

class CampaignContent extends StatefulWidget {
  const CampaignContent({
    super.key,
    required this.api,
    required this.row,
    required this.path,
  });
  final GiveAidApi api;
  final Json row;
  final String path;

  @override
  State<CampaignContent> createState() => _CampaignContentState();
}

class _CampaignContentState extends State<CampaignContent> {
  late Future<Json> checkout = loadCheckout();

  Future<Json> loadCheckout() => widget.api.get(
    '/api/checkout',
    query: {'programmeId': widget.row.str('id')},
  );

  @override
  Widget build(BuildContext context) =>
      FutureBuilder<Json>(future: checkout, builder: campaignPage);

  Widget campaignPage(BuildContext context, AsyncSnapshot<Json> snapshot) {
    final row = widget.row;
    final api = widget.api;
    final path = widget.path;
    final id = row.str('id');
    final checking = snapshot.connectionState != ConnectionState.done;
    final info = snapshot.data;
    final canDonate = !checking && (info?.flag('canPay') ?? false);
    final currency = row.str('currency', 'USD');
    final raised = double.tryParse(row.str('raisedAmount')) ?? 0;
    final target = double.tryParse(row.str('targetAmount')) ?? 0;
    final progress = target > 0 ? (raised / target).clamp(0.0, 1.0) : 0.0;
    final donationCount = int.tryParse(row.str('successfulDonationCount'));
    final causeName = row.str('causeName');
    final ngoName = row.str('ngoName');
    final location = row.str('location');
    final activityStatus = _activityStatus(row);
    final dates = {
      dateLabel(row.str('startsAtUtc')),
      dateLabel(row.str('endsAtUtc')),
    }.where((date) => date.isNotEmpty).join(' – ');
    final canRegister =
        ['Ongoing', 'Upcoming'].contains(row.str('status')) &&
        (DateTime.tryParse(row.str('endsAtUtc'))?.isAfter(DateTime.now()) ??
            false);

    void openDonate() =>
        showPage(context, DonationStart(api: api, programme: row));

    final metaRows = <(IconData, String)>[
      if (ngoName.isNotEmpty) (Icons.apartment_rounded, ngoName),
      if (location.isNotEmpty) (Icons.location_on_outlined, location),
      if (dates.isNotEmpty) (Icons.calendar_today_outlined, dates),
    ];

    return PageScroll(
      footer: canDonate
          ? ActionFooter(
              caption: Text(
                info!.flag('isCampaignSandboxTest')
                    ? 'PayPal Sandbox · USD test funds'
                    : 'PayPal Sandbox',
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(color: muted),
              ),
              button: FilledButton.icon(
                onPressed: openDonate,
                icon: const Icon(Icons.favorite_border_rounded, size: 19),
                label: const Text('Donate to This Campaign'),
              ),
            )
          : null,
      children: [
        Container(
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(22),
            boxShadow: const [
              BoxShadow(
                color: Color(0x18172D24),
                blurRadius: 18,
                offset: Offset(0, 8),
              ),
            ],
          ),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(22),
            child: Stack(
              children: [
                Cover(row.str('coverImageUrl'), api.base, height: 226),
                Positioned.fill(
                  child: IgnorePointer(
                    child: DecoratedBox(
                      decoration: BoxDecoration(
                        gradient: LinearGradient(
                          begin: Alignment.topCenter,
                          end: Alignment.bottomCenter,
                          colors: [
                            const Color(0x3310221C),
                            Colors.transparent,
                            const Color(0xA610221C),
                          ],
                          stops: const [0.0, 0.42, 1.0],
                        ),
                      ),
                    ),
                  ),
                ),
                Positioned(
                  top: 12,
                  left: 12,
                  right: 12,
                  child: Row(
                    children: [
                      if (causeName.isNotEmpty)
                        Flexible(
                          child: DecoratedBox(
                            decoration: BoxDecoration(
                              color: const Color(0xF2FFFDF9),
                              borderRadius: BorderRadius.circular(999),
                            ),
                            child: Padding(
                              padding: const EdgeInsets.symmetric(
                                horizontal: 11,
                                vertical: 5,
                              ),
                              child: Text(
                                causeName,
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: const TextStyle(
                                  fontSize: 12,
                                  fontWeight: FontWeight.w700,
                                  color: teal,
                                ),
                              ),
                            ),
                          ),
                        ),
                      const Spacer(),
                      const SizedBox(width: 8),
                      DecoratedBox(
                        decoration: BoxDecoration(
                          color: const Color(0xCC172D24),
                          borderRadius: BorderRadius.circular(999),
                          border: Border.all(color: const Color(0x33FFFFFF)),
                        ),
                        child: Padding(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 10,
                            vertical: 5,
                          ),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Container(
                                width: 6,
                                height: 6,
                                decoration: BoxDecoration(
                                  color: canDonate ? peach : Colors.white70,
                                  shape: BoxShape.circle,
                                ),
                              ),
                              const SizedBox(width: 6),
                              Text(
                                activityStatus,
                                style: const TextStyle(
                                  fontSize: 11.5,
                                  fontWeight: FontWeight.w700,
                                  color: Colors.white,
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                    ],
                  ),
                ),
                Positioned(
                  left: 12,
                  right: 12,
                  bottom: 12,
                  child: _FundingOverlayPill(
                    campaign: row,
                    onDonateTap: canDonate ? openDonate : null,
                  ),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 18),
        Semantics(
          header: true,
          child: Text(
            row.str('title'),
            style: Theme.of(context).textTheme.headlineMedium?.copyWith(
              color: navy,
              height: 1.2,
              letterSpacing: -0.3,
            ),
          ),
        ),
        if (metaRows.isNotEmpty) ...[
          const SizedBox(height: 14),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
            decoration: BoxDecoration(
              color: Colors.white,
              borderRadius: BorderRadius.circular(18),
              border: Border.all(color: edge),
            ),
            child: Column(
              children: [
                for (var i = 0; i < metaRows.length; i++) ...[
                  if (i > 0)
                    const Padding(
                      padding: EdgeInsets.symmetric(vertical: 9),
                      child: Divider(height: 1, color: edge),
                    ),
                  Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Container(
                        width: 28,
                        height: 28,
                        decoration: BoxDecoration(
                          color: mint,
                          borderRadius: BorderRadius.circular(9),
                        ),
                        child: Icon(metaRows[i].$1, size: 15, color: teal),
                      ),
                      const SizedBox(width: 11),
                      Expanded(
                        child: Padding(
                          padding: const EdgeInsets.only(top: 4),
                          child: Text(
                            metaRows[i].$2,
                            style: Theme.of(context).textTheme.bodyMedium
                                ?.copyWith(
                                  color: i == 0 ? navy : muted,
                                  fontWeight: i == 0
                                      ? FontWeight.w600
                                      : FontWeight.w500,
                                  height: 1.35,
                                ),
                          ),
                        ),
                      ),
                    ],
                  ),
                ],
              ],
            ),
          ),
        ],
        const SizedBox(height: 16),
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(20),
            border: Border.all(color: edge),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text(
                          'FUNDRAISING PROGRESS',
                          style: TextStyle(
                            fontSize: 11,
                            fontWeight: FontWeight.w700,
                            letterSpacing: 0.7,
                            color: muted,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          money(row.str('raisedAmount'), currency),
                          style: Theme.of(context).textTheme.headlineSmall
                              ?.copyWith(
                                color: teal,
                                fontWeight: FontWeight.w800,
                              ),
                        ),
                      ],
                    ),
                  ),
                  if (target > 0) ...[
                    const SizedBox(width: 10),
                    Container(
                      padding: const EdgeInsets.symmetric(
                        horizontal: 10,
                        vertical: 5,
                      ),
                      decoration: BoxDecoration(
                        color: mint,
                        borderRadius: BorderRadius.circular(999),
                      ),
                      child: Text(
                        '${(progress * 100).toStringAsFixed(1)}%',
                        style: const TextStyle(
                          color: teal,
                          fontSize: 12.5,
                          fontWeight: FontWeight.w800,
                        ),
                      ),
                    ),
                  ],
                ],
              ),
              if (target > 0) ...[
                const SizedBox(height: 12),
                _AnimatedDonateBar(
                  progress: progress,
                  trackColor: _lightClay,
                  fillColor: peach,
                  height: 8,
                ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text(
                            'Goal',
                            style: TextStyle(fontSize: 11.5, color: muted),
                          ),
                          const SizedBox(height: 2),
                          Text(
                            money(row.str('targetAmount'), currency),
                            style: const TextStyle(
                              fontSize: 14,
                              fontWeight: FontWeight.w700,
                              color: navy,
                            ),
                          ),
                        ],
                      ),
                    ),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.end,
                        children: [
                          Text(
                            donationCount != null ? 'Supporters' : 'Status',
                            style: const TextStyle(fontSize: 11.5, color: muted),
                          ),
                          const SizedBox(height: 2),
                          Text(
                            donationCount != null
                                ? '$donationCount ${donationCount == 1 ? 'donation' : 'donations'}'
                                : activityStatus,
                            textAlign: TextAlign.end,
                            style: const TextStyle(
                              fontSize: 14,
                              fontWeight: FontWeight.w700,
                              color: navy,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ],
              if (!canDonate) ...[
                const SizedBox(height: 12),
                Container(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 12,
                    vertical: 10,
                  ),
                  decoration: BoxDecoration(
                    color: const Color(0xFFFAF7F0),
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: edge),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Semantics(
                        liveRegion: true,
                        child: Text(
                          checking
                              ? 'Checking donation availability…'
                              : info?.str(
                                      'issue',
                                      'Donations are currently closed.',
                                    ) ??
                                    'Could not check donation availability.',
                          style: const TextStyle(fontSize: 13, color: muted),
                        ),
                      ),
                      if (!checking && snapshot.hasError)
                        Align(
                          alignment: Alignment.centerLeft,
                          child: TextButton(
                            onPressed: () =>
                                setState(() => checkout = loadCheckout()),
                            child: const Text('Try again'),
                          ),
                        ),
                    ],
                  ),
                ),
              ],
            ],
          ),
        ),
        if (canRegister) ...[
          const SizedBox(height: 12),
          Material(
            color: const Color(0xFFEDF4EF),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(18),
              side: const BorderSide(color: Color(0xFFC8DDD0)),
            ),
            clipBehavior: Clip.antiAlias,
            child: InkWell(
              onTap: () async {
                if (await requireMember(context, api) && context.mounted) {
                  await showPage(
                    context,
                    RegisterInterest(api: api, programme: row),
                  );
                }
              },
              child: Padding(
                padding: const EdgeInsets.symmetric(
                  horizontal: 14,
                  vertical: 13,
                ),
                child: Row(
                  children: [
                    Container(
                      width: 40,
                      height: 40,
                      decoration: BoxDecoration(
                        color: teal,
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: const Icon(
                        Icons.event_available_rounded,
                        color: Colors.white,
                        size: 20,
                      ),
                    ),
                    const SizedBox(width: 12),
                    const Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            'Register your interest',
                            style: TextStyle(
                              fontSize: 14.5,
                              fontWeight: FontWeight.w700,
                              color: navy,
                            ),
                          ),
                          SizedBox(height: 2),
                          Text(
                            'Join or get activity updates directly',
                            style: TextStyle(fontSize: 12.5, color: muted),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(width: 8),
                    const Icon(
                      Icons.arrow_forward_ios_rounded,
                      size: 15,
                      color: teal,
                    ),
                  ],
                ),
              ),
            ),
          ),
        ],
        const SizedBox(height: 10),
        IntrinsicHeight(
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Expanded(
                child: _CampaignQuickCard(
                  icon: Icons.timeline_rounded,
                  title: 'Campaign updates',
                  subtitle: 'Progress & news',
                  onTap: () => showPage(
                    context,
                    CampaignUpdates(api: api, path: path, programmeId: id),
                  ),
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: _CampaignQuickCard(
                  icon: Icons.receipt_long_outlined,
                  title: 'Use of Funds',
                  subtitle: 'Budget breakdown',
                  onTap: () =>
                      showPage(context, FundsPage(api: api, programmeId: id)),
                ),
              ),
            ],
          ),
        ),
        const SectionTitle('About this campaign'),
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(18),
            border: Border.all(color: edge),
          ),
          child: Article(
            base: api.base,
            html: row.str('bodyHtml'),
            plain: row.str('description'),
          ),
        ),
        const SectionTitle('Transparency & partners'),
        LinkTile(
          icon: Icons.favorite_border_rounded,
          title: 'Donation History',
          onTap: () =>
              showPage(context, CampaignDonations(api: api, path: path)),
        ),
        LinkTile(
          icon: Icons.handshake_outlined,
          title: 'Sponsors and partners',
          onTap: () => showPage(context, SponsorPage(api: api, id: id)),
        ),
      ],
    );
  }
}

class _CampaignQuickCard extends StatelessWidget {
  const _CampaignQuickCard({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: edge),
      ),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(13),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Container(
                    width: 34,
                    height: 34,
                    decoration: BoxDecoration(
                      color: mint,
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: Icon(icon, size: 18, color: teal),
                  ),
                  const Spacer(),
                  const Icon(
                    Icons.arrow_forward_rounded,
                    size: 16,
                    color: muted,
                  ),
                ],
              ),
              const SizedBox(height: 10),
              Text(
                title,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(
                  fontSize: 13.5,
                  fontWeight: FontWeight.w700,
                  color: navy,
                  height: 1.25,
                ),
              ),
              const SizedBox(height: 2),
              Text(
                subtitle,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(fontSize: 11.5, color: muted),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class CampaignUpdates extends StatelessWidget {
  const CampaignUpdates({
    super.key,
    required this.api,
    required this.path,
    required this.programmeId,
  });
  final GiveAidApi api;
  final String path;
  final String programmeId;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Campaign updates',
    body: ResultList(
      empty: 'No updates have been published.',
      load: (page, _) => api.get('/api$path/updates', query: {'page': '$page'}),
      header: AsyncContent<Json>(
        load: () => api.get(
          '/api/posts',
          query: {'kind': 'CampaignUpdate', 'programmeId': programmeId},
        ),
        builder: (data) => Column(
          children: [
            for (final post in data.rows('items'))
              LinkTile(
                icon: Icons.article_outlined,
                title: post.object('content').str('title'),
                onTap: () => showPage(
                  context,
                  AppPage(
                    title: 'Update',
                    body: PageScroll(
                      children: [
                        Text(
                          post.object('content').str('title'),
                          style: Theme.of(context).textTheme.headlineMedium,
                        ),
                        Article(
                          base: api.base,
                          html: post.object('content').str('bodyHtml'),
                          plain: post.object('content').str('summary'),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
      row: (_, row) => Panel(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              row.str('title'),
              style: Theme.of(context).textTheme.titleMedium,
            ),
            Text(dateLabel(row.str('publishedAtUtc'))),
            const SizedBox(height: 6),
            Text(row.str('content')),
          ],
        ),
      ),
    ),
  );
}

class SponsorPage extends StatelessWidget {
  const SponsorPage({super.key, required this.api, required this.id});
  final GiveAidApi api;
  final String id;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Sponsors and partners',
    body: AsyncContent<List<Json>>(
      load: () async => (await api.request(
        '/api/accountability/campaigns/$id/sponsors',
      ) as List).whereType<Json>().toList(),
      builder: (rows) => PageScroll(
        children: [
          if (rows.isEmpty)
            const PageMessage('No campaign sponsors have been published.'),
          for (final row in rows)
            Panel(
              child: ListTile(
                leading: const Icon(Icons.handshake_outlined),
                title: Text(row.str('name')),
                subtitle: Text(row.str('role')),
                onTap: webUri(api.website, row.str('websiteUrl')) == null
                    ? null
                    : () => openExternal(
                        context,
                        webUri(api.website, row.str('websiteUrl')),
                      ),
              ),
            ),
        ],
      ),
    ),
  );
}
