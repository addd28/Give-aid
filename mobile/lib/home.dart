import 'package:flutter/material.dart';

import 'api.dart';
import 'discover.dart';
import 'donations.dart';
import 'explore.dart';
import 'ui.dart';
import 'volunteer.dart';

class Landing extends StatelessWidget {
  const Landing({super.key, required this.api, required this.onGive});
  final GiveAidApi api;
  final VoidCallback onGive;
  static const _showImpactSummary = true;

  @override
  Widget build(BuildContext context) => PageScroll(
    children: [
      _HomeHero(onGive: onGive),
      const SizedBox(height: 16),
      IntrinsicHeight(
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Expanded(
              child: _QuickAction(
                icon: Icons.volunteer_activism_rounded,
                iconBg: mint,
                iconColor: teal,
                label: 'Donate to Give-AID',
                subtitle: 'Support the mission',
                onTap: () => showPage(context, DonationStart(api: api)),
              ),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: _QuickAction(
                icon: Icons.groups_rounded,
                iconBg: mint,
                iconColor: teal,
                label: 'Volunteer openings',
                subtitle: 'Join open roles',
                onTap: () => showPage(
                  context,
                  AppPage(
                    title: 'Volunteer openings',
                    body: OpeningsList(api: api),
                  ),
                ),
              ),
            ),
          ],
        ),
      ),
      SectionTitle('Featured campaigns', action: 'View all', onAction: onGive),
      AsyncContent<Json>(
        load: () => api.get(
          '/api/programmes',
          query: {
            'pageSize': '5',
            'acceptsDonations': 'true',
            'sort': 'most-funded',
          },
        ),
        builder: (data) => data.rows('items').isEmpty
            ? const PageMessage('Browse campaigns to find a cause to support.')
            : FeaturedCampaignShelf(api: api, campaigns: data.rows('items')),
      ),
      SectionTitle(
        'Our partners',
        action: 'View all',
        onAction: () => showPage(context, PartnersPage(api: api)),
      ),
      AsyncContent<Json>(
        load: () => api.get('/api/partners', query: {'pageSize': '12'}),
        builder: (data) {
          final partners = data.rows('items');
          if (partners.isEmpty) {
            return const PageMessage('No partners have been published.');
          }
          return SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                for (final partner in partners)
                  Padding(
                    padding: const EdgeInsets.only(right: 10),
                    child: _PartnerChip(
                      partner: partner,
                      base: api.base,
                      onTap: () => showPage(
                        context,
                        PartnerDetail(api: api, partner: partner),
                      ),
                    ),
                  ),
              ],
            ),
          );
        },
      ),
      SectionTitle(
        'Upcoming activities',
        action: 'View all',
        onAction: () => showPage(
          context,
          AppPage(
            title: 'Activities',
            body: CampaignList(api: api, activities: true),
          ),
        ),
      ),
      AsyncContent<List<Json>>(
        load: () => upcomingActivities(api),
        builder: (activities) {
          if (activities.isEmpty) {
            return Container(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 13),
              decoration: BoxDecoration(
                color: Colors.white,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: edge),
              ),
              child: Row(
                children: [
                  Container(
                    width: 36,
                    height: 36,
                    decoration: BoxDecoration(
                      color: const Color(0xFFF3EFE6),
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: const Icon(
                      Icons.event_note_outlined,
                      size: 18,
                      color: muted,
                    ),
                  ),
                  const SizedBox(width: 12),
                  const Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'No activities are scheduled yet.',
                          style: TextStyle(
                            fontSize: 13.5,
                            fontWeight: FontWeight.w700,
                            color: navy,
                          ),
                        ),
                        SizedBox(height: 2),
                        Text(
                          'Check back soon for new community events.',
                          style: TextStyle(fontSize: 12, color: muted),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            );
          }
          return LayoutBuilder(
            builder: (context, size) => SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  for (final activity in activities)
                    Padding(
                      padding: const EdgeInsets.only(right: 12),
                      child: SizedBox(
                        width: (size.maxWidth * .78)
                            .clamp(220.0, 320.0)
                            .toDouble(),
                        child: _ActivityPreview(api: api, row: activity),
                      ),
                    ),
                ],
              ),
            ),
          );
        },
      ),
      SectionTitle(
        'Browse by cause',
        action: 'View all',
        onAction: () => showPage(context, CauseDirectoryPage(api: api)),
      ),
      AsyncContent<Json>(
        load: () => api.get('/api/causes', query: {'pageSize': '4'}),
        builder: (data) {
          final causes = data.rows('items');
          if (causes.isEmpty) {
            return const PageMessage('No causes have been published.');
          }
          return Column(
            children: [
              for (var i = 0; i < causes.length; i += 2) ...[
                if (i > 0) const SizedBox(height: 10),
                IntrinsicHeight(
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Expanded(
                        child: _CauseCard(
                          row: causes[i],
                          index: i,
                          onTap: () => showPage(
                            context,
                            AppPage(
                              title: 'Find campaigns',
                              body: CampaignList(
                                api: api,
                                initialCauseId: causes[i].str('id'),
                                initialCauseName: causes[i].str('name'),
                              ),
                            ),
                          ),
                        ),
                      ),
                      const SizedBox(width: 10),
                      Expanded(
                        child: i + 1 < causes.length
                            ? _CauseCard(
                                row: causes[i + 1],
                                index: i + 1,
                                onTap: () => showPage(
                                  context,
                                  AppPage(
                                    title: 'Find campaigns',
                                    body: CampaignList(
                                      api: api,
                                      initialCauseId: causes[i + 1].str('id'),
                                      initialCauseName:
                                          causes[i + 1].str('name'),
                                    ),
                                  ),
                                ),
                              )
                            : const SizedBox.shrink(),
                      ),
                    ],
                  ),
                ),
              ],
            ],
          );
        },
      ),
      if (_showImpactSummary) ...[
        const SizedBox(height: 26),
        _Impact(api: api, onGive: onGive),
      ],
    ],
  );
}

class _HomeHero extends StatelessWidget {
  const _HomeHero({required this.onGive});
  final VoidCallback onGive;

  @override
  Widget build(BuildContext context) => Container(
    decoration: BoxDecoration(
      borderRadius: BorderRadius.circular(26),
      boxShadow: const [
        BoxShadow(
          color: Color(0x22172D24),
          blurRadius: 22,
          offset: Offset(0, 10),
        ),
      ],
    ),
    child: ClipRRect(
      borderRadius: BorderRadius.circular(26),
      child: Stack(
        children: [
          Positioned.fill(
            child: Image.asset(
              'assets/campaign-hero.webp',
              fit: BoxFit.cover,
              alignment: const Alignment(.25, -.18),
              excludeFromSemantics: true,
            ),
          ),
          const Positioned.fill(
            child: DecoratedBox(
              decoration: BoxDecoration(
                gradient: LinearGradient(
                  begin: Alignment.topCenter,
                  end: Alignment.bottomCenter,
                  colors: [
                    Color(0x40162E27),
                    Color(0x18162E27),
                    Color(0xCC162E27),
                    Color(0xF5122620),
                  ],
                  stops: [0.0, 0.34, 0.72, 1.0],
                ),
              ),
            ),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(18, 16, 18, 18),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 11,
                    vertical: 5,
                  ),
                  decoration: BoxDecoration(
                    color: const Color(0xCC162E27),
                    borderRadius: BorderRadius.circular(999),
                    border: Border.all(color: const Color(0x40FFFFFF)),
                  ),
                  child: const Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      SizedBox(
                        width: 7,
                        height: 7,
                        child: DecoratedBox(
                          decoration: BoxDecoration(
                            color: peach,
                            shape: BoxShape.circle,
                          ),
                        ),
                      ),
                      SizedBox(width: 7),
                      Text(
                        'COMMUNITY GIVING',
                        style: TextStyle(
                          color: Colors.white,
                          fontSize: 10.5,
                          fontWeight: FontWeight.w800,
                          letterSpacing: 0.9,
                        ),
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: 112),
                Text(
                  'Give where it matters.',
                  style: Theme.of(context).textTheme.headlineLarge?.copyWith(
                    color: Colors.white,
                    height: 1.12,
                    letterSpacing: -0.4,
                  ),
                ),
                const SizedBox(height: 7),
                const Text(
                  'Find a cause to support or a way to get involved.',
                  style: TextStyle(
                    color: Color(0xFFE9F0EB),
                    fontSize: 14.5,
                    height: 1.4,
                  ),
                ),
                const SizedBox(height: 15),
                FilledButton.icon(
                  onPressed: onGive,
                  icon: const Icon(Icons.arrow_forward_rounded, size: 18),
                  iconAlignment: IconAlignment.end,
                  label: const Text('Explore campaigns'),
                  style: FilledButton.styleFrom(
                    backgroundColor: teal,
                    foregroundColor: Colors.white,
                    side: const BorderSide(color: Color(0x38FFFFFF)),
                    padding: const EdgeInsets.symmetric(
                      horizontal: 20,
                      vertical: 13,
                    ),
                    shape: const StadiumBorder(),
                    textStyle: const TextStyle(
                      fontSize: 14.5,
                      fontWeight: FontWeight.w700,
                    ),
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

class _QuickAction extends StatelessWidget {
  const _QuickAction({
    required this.icon,
    required this.iconBg,
    required this.iconColor,
    required this.label,
    required this.subtitle,
    required this.onTap,
  });
  final IconData icon;
  final Color iconBg;
  final Color iconColor;
  final String label;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => OutlinedButton(
    onPressed: onTap,
    style: OutlinedButton.styleFrom(
      foregroundColor: navy,
      backgroundColor: Colors.white,
      side: const BorderSide(color: edge),
      padding: const EdgeInsets.all(13),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      alignment: Alignment.topLeft,
    ),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Container(
              width: 36,
              height: 36,
              decoration: BoxDecoration(
                color: iconBg,
                borderRadius: BorderRadius.circular(11),
              ),
              child: Icon(icon, size: 19, color: iconColor),
            ),
            const Spacer(),
            const Icon(Icons.north_east_rounded, size: 15, color: muted),
          ],
        ),
        const SizedBox(height: 11),
        Text(
          label,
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
          style: const TextStyle(
            fontSize: 11.5,
            fontWeight: FontWeight.w500,
            color: muted,
          ),
        ),
      ],
    ),
  );
}

class _PartnerChip extends StatelessWidget {
  const _PartnerChip({
    required this.partner,
    required this.base,
    required this.onTap,
  });
  final Json partner;
  final Uri base;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final logo = webUri(base, partner.str('logoUrl'));
    final name = partner.str('name');
    final words = name
        .replaceFirst(RegExp(r'^\[Simulation\]\s*'), '')
        .trim()
        .split(RegExp(r'\s+'));
    final mark = words
        .where((word) => word.isNotEmpty)
        .take(2)
        .map((word) => word.characters.first)
        .join()
        .toUpperCase();
    final fallback = ColoredBox(
      color: mint,
      child: Center(
        child: Text(
          mark,
          style: const TextStyle(
            color: teal,
            fontWeight: FontWeight.w800,
            fontSize: 14,
          ),
        ),
      ),
    );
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
          padding: const EdgeInsets.fromLTRB(10, 10, 14, 10),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              ClipOval(
                child: SizedBox(
                  width: 38,
                  height: 38,
                  child: logo == null || logo.path.toLowerCase().endsWith('.svg')
                      ? fallback
                      : Image.network(
                          '$logo',
                          fit: BoxFit.contain,
                          errorBuilder: (_, _, _) => fallback,
                        ),
                ),
              ),
              const SizedBox(width: 10),
              ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 148),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(
                      name,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(
                        fontSize: 13,
                        fontWeight: FontWeight.w700,
                        color: navy,
                      ),
                    ),
                    const SizedBox(height: 1),
                    const Text(
                      'Partner',
                      style: TextStyle(fontSize: 11, color: muted),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _ActivityPreview extends StatelessWidget {
  const _ActivityPreview({required this.api, required this.row});
  final GiveAidApi api;
  final Json row;

  @override
  Widget build(BuildContext context) {
    final start = dateLabel(row.str('startsAtUtc'));
    final location = row.str('location');
    return Card(
      margin: EdgeInsets.zero,
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () =>
            showPage(context, CampaignDetail(api: api, slug: row.str('slug'))),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Stack(
              children: [
                Cover(row.str('coverImageUrl'), api.base, height: 136),
                if (start.isNotEmpty)
                  Positioned(
                    top: 10,
                    left: 10,
                    child: Container(
                      padding: const EdgeInsets.symmetric(
                        horizontal: 9,
                        vertical: 5,
                      ),
                      decoration: BoxDecoration(
                        color: const Color(0xF2FFFDF9),
                        borderRadius: BorderRadius.circular(999),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          const Icon(
                            Icons.calendar_today_outlined,
                            size: 12,
                            color: teal,
                          ),
                          const SizedBox(width: 5),
                          Text(
                            start,
                            style: const TextStyle(
                              fontSize: 11.5,
                              fontWeight: FontWeight.w700,
                              color: teal,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
              ],
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(13, 12, 13, 13),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    row.str('title'),
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      color: navy,
                      fontSize: 15,
                      height: 1.25,
                    ),
                  ),
                  if (location.isNotEmpty) ...[
                    const SizedBox(height: 6),
                    Row(
                      children: [
                        const Icon(
                          Icons.location_on_outlined,
                          size: 13.5,
                          color: muted,
                        ),
                        const SizedBox(width: 4),
                        Expanded(
                          child: Text(
                            location,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(fontSize: 12, color: muted),
                          ),
                        ),
                      ],
                    ),
                  ],
                  const SizedBox(height: 10),
                  const Row(
                    children: [
                      Text(
                        'View details',
                        style: TextStyle(
                          fontSize: 12.5,
                          fontWeight: FontWeight.w700,
                          color: teal,
                        ),
                      ),
                      SizedBox(width: 4),
                      Icon(Icons.arrow_forward_rounded, size: 14, color: teal),
                    ],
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

class _CauseCard extends StatelessWidget {
  const _CauseCard({
    required this.row,
    required this.index,
    required this.onTap,
  });
  final Json row;
  final int index;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final slug = row.str('slug').toLowerCase();
    final icon = switch (slug) {
      'children' => Icons.child_care_rounded,
      'disabled' ||
      'people-with-disabilities' => Icons.accessible_forward_rounded,
      'education' => Icons.school_rounded,
      'environment' => Icons.eco_rounded,
      'health' || 'healthcare' => Icons.health_and_safety_rounded,
      'elderly' || 'older-people' => Icons.elderly_rounded,
      'employment' => Icons.work_outline_rounded,
      _ => Icons.favorite_rounded,
    };
    final tint = const [
      Color(0xFFE5F0EA),
      Color(0xFFFCE9DF),
      Color(0xFFE8EEF7),
      Color(0xFFF6EED9),
    ][index % 4];
    final iconColor = const [
      teal,
      terracotta,
      Color(0xFF36597E),
      Color(0xFF8C6924),
    ][index % 4];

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
          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
          child: Row(
            children: [
              Container(
                width: 32,
                height: 32,
                decoration: BoxDecoration(
                  color: tint,
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Icon(icon, color: iconColor, size: 17),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  row.str('name'),
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    color: navy,
                    fontSize: 13.5,
                    fontWeight: FontWeight.w700,
                    height: 1.2,
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Impact extends StatelessWidget {
  const _Impact({required this.api, required this.onGive});
  final GiveAidApi api;
  final VoidCallback onGive;

  @override
  Widget build(BuildContext context) => Container(
    decoration: BoxDecoration(
      gradient: const LinearGradient(
        begin: Alignment.topLeft,
        end: Alignment.bottomRight,
        colors: [Color(0xFF1F3E35), Color(0xFF336052)],
      ),
      borderRadius: BorderRadius.circular(24),
      border: Border.all(color: const Color(0x2EFAF7F0)),
      boxShadow: const [
        BoxShadow(
          color: Color(0x22172D24),
          blurRadius: 18,
          offset: Offset(0, 8),
        ),
      ],
    ),
    clipBehavior: Clip.antiAlias,
    child: Stack(
      children: [
        Positioned(
          right: -28,
          top: -30,
          child: IgnorePointer(
            child: Container(
              width: 136,
              height: 136,
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                color: Colors.white.withValues(alpha: 0.05),
              ),
            ),
          ),
        ),
        Padding(
          padding: const EdgeInsets.all(20),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  DecoratedBox(
                    decoration: BoxDecoration(
                      color: const Color(0x1FFAF7F0),
                      borderRadius: BorderRadius.circular(999),
                      border: Border.all(color: const Color(0x2EFAF7F0)),
                    ),
                    child: const Padding(
                      padding: EdgeInsets.symmetric(
                        horizontal: 10,
                        vertical: 4,
                      ),
                      child: Text(
                        'PUBLIC IMPACT OVERVIEW',
                        style: TextStyle(
                          color: Color(0xFFDCE8DD),
                          fontSize: 10.5,
                          fontWeight: FontWeight.w700,
                          letterSpacing: 1.1,
                        ),
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              Text(
                'Our community, in numbers.',
                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                  color: const Color(0xFFFAF7F0),
                  fontWeight: FontWeight.w800,
                ),
              ),
              const SizedBox(height: 14),
              AsyncContent<Json>(
                load: () => api.get('/api/statistics'),
                builder: (data) {
                  final totalRaw = data.str('totalDonations');
                  final metrics = [
                    if (totalRaw.isNotEmpty)
                      (
                        label: 'Total donations',
                        value: money(totalRaw, 'USD'),
                        highlight: true,
                      ),
                    if (data.str('activeCampaigns').isNotEmpty)
                      (
                        label: 'Active campaigns',
                        value: data.str('activeCampaigns'),
                        highlight: false,
                      ),
                    if (data.str('ngoPartners').isNotEmpty)
                      (
                        label: 'NGO partners',
                        value: data.str('ngoPartners'),
                        highlight: false,
                      ),
                    if (data.str('completedProjects').isNotEmpty)
                      (
                        label: 'Completed projects',
                        value: data.str('completedProjects'),
                        highlight: false,
                      ),
                  ];
                  if (metrics.isEmpty) {
                    return const Text(
                      'Live figures will appear once campaigns record activity.',
                      style: TextStyle(color: Color(0xFFDCE8DD), fontSize: 13),
                    );
                  }
                  return LayoutBuilder(
                    builder: (context, constraints) {
                      final tileWidth = (constraints.maxWidth - 10) / 2;
                      return Wrap(
                        spacing: 10,
                        runSpacing: 10,
                        children: [
                          for (final metric in metrics)
                            SizedBox(
                              width: tileWidth,
                              child: DecoratedBox(
                                decoration: BoxDecoration(
                                  color: metric.highlight
                                      ? const Color(0x28E7AA8D)
                                      : const Color(0x18FAF7F0),
                                  borderRadius: BorderRadius.circular(15),
                                  border: Border.all(
                                    color: metric.highlight
                                        ? const Color(0x55E7AA8D)
                                        : const Color(0x24FAF7F0),
                                  ),
                                ),
                                child: Padding(
                                  padding: const EdgeInsets.all(13),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        metric.value,
                                        style: TextStyle(
                                          color: metric.highlight
                                              ? peach
                                              : const Color(0xFFFAF7F0),
                                          fontSize: 22,
                                          fontWeight: FontWeight.w800,
                                        ),
                                      ),
                                      const SizedBox(height: 3),
                                      Text(
                                        metric.label,
                                        style: const TextStyle(
                                          color: Color(0xFFDCE8DD),
                                          fontSize: 12,
                                          fontWeight: FontWeight.w500,
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                            ),
                        ],
                      );
                    },
                  );
                },
              ),
              const SizedBox(height: 16),
              FilledButton.icon(
                onPressed: onGive,
                icon: const Icon(Icons.arrow_forward_rounded, size: 18),
                iconAlignment: IconAlignment.end,
                label: const Text('Explore active campaigns'),
                style: FilledButton.styleFrom(
                  backgroundColor: const Color(0xFFFAF7F0),
                  foregroundColor: navy,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14),
                  ),
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}
