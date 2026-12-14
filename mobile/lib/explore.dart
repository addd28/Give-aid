import 'package:flutter/material.dart';

import 'api.dart';
import 'discover.dart';
import 'gallery.dart';
import 'ui.dart';
import 'volunteer.dart';

const _exploreAccent = Color(0xFFA84225);
const _exploreBlue = Color(0xFFE5EEF2);

Future<List<Json>> upcomingActivities(GiveAidApi api, {int limit = 4}) async {
  const pageSize = 12;
  final after = DateTime.now();
  final upcoming = <Json>[];
  for (var page = 1; upcoming.length < limit; page++) {
    final data = await api.get(
      '/api/programmes',
      query: {
        'status': 'Upcoming',
        'sort': 'soonest',
        'page': '$page',
        'pageSize': '$pageSize',
      },
    );
    final rows = data.rows('items');
    upcoming.addAll(
      rows.where(
        (row) =>
            DateTime.tryParse(row.str('startsAtUtc'))?.isAfter(after) ?? false,
      ),
    );
    final total = int.tryParse(data.str('totalCount'));
    if (rows.length < pageSize || (total != null && page * pageSize >= total)) {
      break;
    }
  }
  return upcoming.take(limit).toList();
}

class ExplorePage extends StatelessWidget {
  const ExplorePage({super.key, required this.api, required this.onSearch});

  final GiveAidApi api;
  final VoidCallback onSearch;

  void _openActivities(BuildContext context) => showPage(
    context,
    AppPage(
      title: 'Campaign activities',
      body: CampaignList(api: api, activities: true),
    ),
  );

  void _openVolunteering(BuildContext context) => showPage(
    context,
    AppPage(
      title: 'Volunteer openings',
      body: OpeningsList(api: api),
    ),
  );

  @override
  Widget build(BuildContext context) {
    return PageScroll(
      children: [
        Material(
          color: Colors.white,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(16),
            side: const BorderSide(color: edge),
          ),
          clipBehavior: Clip.antiAlias,
          child: InkWell(
            onTap: onSearch,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(10, 10, 14, 10),
              child: Row(
                children: [
                  Container(
                    width: 34,
                    height: 34,
                    decoration: BoxDecoration(
                      color: mint,
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: const Icon(
                      Icons.search_rounded,
                      size: 19,
                      color: teal,
                    ),
                  ),
                  const SizedBox(width: 11),
                  const Expanded(
                    child: Text(
                      'Find a campaign',
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: TextStyle(
                        fontSize: 14.5,
                        fontWeight: FontWeight.w500,
                        color: muted,
                      ),
                    ),
                  ),
                  const Icon(
                    Icons.arrow_forward_rounded,
                    size: 17,
                    color: teal,
                  ),
                ],
              ),
            ),
          ),
        ),
        const SectionTitle('Ways to take part'),
        LayoutBuilder(
          builder: (context, constraints) {
            const gap = 10.0;
            final largeText = MediaQuery.textScalerOf(context).scale(16) > 22;
            final cardWidth = constraints.maxWidth < 300 || largeText
                ? constraints.maxWidth
                : (constraints.maxWidth - gap) / 2;
            final destinations = [
              (
                title: 'Volunteer',
                subtitle: 'Open roles',
                icon: Icons.groups_rounded,
                iconBg: mint,
                iconColor: teal,
                open: () => _openVolunteering(context),
              ),
              (
                title: 'Activities',
                subtitle: 'Events & dates',
                icon: Icons.event_available_rounded,
                iconBg: const Color(0xFFFCE9DF),
                iconColor: terracotta,
                open: () => _openActivities(context),
              ),
              (
                title: 'Organisations',
                subtitle: 'Nonprofit teams',
                icon: Icons.apartment_rounded,
                iconBg: const Color(0xFFE6EEF6),
                iconColor: const Color(0xFF31577E),
                open: () => showPage(context, NgoDirectoryPage(api: api)),
              ),
              (
                title: 'Partners',
                subtitle: 'Supporting allies',
                icon: Icons.handshake_rounded,
                iconBg: const Color(0xFFF6EED9),
                iconColor: const Color(0xFF8C6924),
                open: () => showPage(context, PartnersPage(api: api)),
              ),
            ];
            return Wrap(
              spacing: gap,
              runSpacing: gap,
              children: [
                for (final destination in destinations)
                  SizedBox(
                    width: cardWidth,
                    child: _ExploreTile(
                      title: destination.title,
                      subtitle: destination.subtitle,
                      icon: destination.icon,
                      iconBg: destination.iconBg,
                      iconColor: destination.iconColor,
                      onTap: destination.open,
                    ),
                  ),
              ],
            );
          },
        ),
        const SizedBox(height: 10),
        Material(
          color: Colors.white,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(18),
            side: const BorderSide(color: edge),
          ),
          clipBehavior: Clip.antiAlias,
          child: InkWell(
            onTap: () => showPage(context, GalleryPage(api: api)),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 13),
              child: Row(
                children: [
                  Container(
                    width: 38,
                    height: 38,
                    decoration: BoxDecoration(
                      color: mint,
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: const Icon(
                      Icons.photo_library_outlined,
                      size: 19,
                      color: teal,
                    ),
                  ),
                  const SizedBox(width: 12),
                  const Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Photo gallery',
                          style: TextStyle(
                            fontSize: 14.5,
                            fontWeight: FontWeight.w700,
                            color: navy,
                          ),
                        ),
                        SizedBox(height: 1),
                        Text(
                          'Stories & moments from the field',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: TextStyle(fontSize: 12, color: muted),
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(width: 8),
                  const Icon(
                    Icons.chevron_right_rounded,
                    size: 20,
                    color: muted,
                  ),
                ],
              ),
            ),
          ),
        ),
        SectionTitle(
          'Upcoming activities',
          action: 'See all',
          onAction: () => _openActivities(context),
        ),
        AsyncContent<List<Json>>(
          load: () => upcomingActivities(api, limit: 2),
          builder: (rows) {
            if (rows.isEmpty) {
              return const _CompactEmptyCard(
                icon: Icons.event_note_outlined,
                title: 'No upcoming activities yet',
                subtitle: 'Check back soon or explore ongoing campaigns.',
              );
            }
            return Column(
              children: [
                _ActivityFeature(api: api, campaign: rows.first),
                if (rows.length > 1)
                  LinkTile(
                    icon: Icons.event_outlined,
                    title: rows[1].str('title'),
                    subtitle: dateLabel(rows[1].str('startsAtUtc')),
                    onTap: () => showPage(
                      context,
                      CampaignDetail(api: api, slug: rows[1].str('slug')),
                    ),
                  ),
              ],
            );
          },
        ),
        SectionTitle(
          'Causes',
          action: 'See all',
          onAction: () => showPage(context, CauseDirectoryPage(api: api)),
        ),
        AsyncContent<Json>(
          load: () => api.get('/api/causes', query: const {'pageSize': '8'}),
          builder: (data) {
            final rows = data.rows('items');
            if (rows.isEmpty) {
              return const _CompactEmptyCard(
                icon: Icons.category_outlined,
                title: 'No causes published yet',
                subtitle: 'Causes will appear here once added.',
              );
            }
            return LayoutBuilder(
              builder: (context, constraints) {
                const gap = 10.0;
                final cardWidth = constraints.maxWidth < 300
                    ? constraints.maxWidth
                    : (constraints.maxWidth - gap) / 2;
                return Wrap(
                  spacing: gap,
                  runSpacing: gap,
                  children: [
                    for (var i = 0; i < rows.length; i++)
                      SizedBox(
                        width: cardWidth,
                        child: _ExploreCauseCard(
                          cause: rows[i],
                          index: i,
                          onTap: () => showPage(
                            context,
                            _DirectoryCampaigns(
                              api: api,
                              directory: _Directory.causes,
                              entry: rows[i],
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
        SectionTitle(
          'Volunteer openings',
          action: 'See all',
          onAction: () => _openVolunteering(context),
        ),
        AsyncContent<Json>(
          load: () => api.get(
            '/api/volunteer-opportunities',
            query: const {'pageSize': '3'},
          ),
          builder: (data) {
            final rows = data.rows('items');
            if (rows.isEmpty) {
              return const _CompactEmptyCard(
                icon: Icons.groups_outlined,
                title: 'No open volunteer roles yet',
                subtitle: 'Published opportunities will appear here.',
              );
            }
            return Container(
              decoration: BoxDecoration(
                color: Colors.white,
                borderRadius: BorderRadius.circular(18),
                border: Border.all(color: edge),
              ),
              clipBehavior: Clip.antiAlias,
              child: Column(
                children: [
                  for (var i = 0; i < rows.length; i++) ...[
                    if (i > 0) const Divider(height: 1, color: edge),
                    InkWell(
                      onTap: () => showPage(
                        context,
                        OpeningDetail(api: api, id: rows[i].str('id')),
                      ),
                      child: Padding(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 14,
                          vertical: 12,
                        ),
                        child: Row(
                          children: [
                            Container(
                              width: 34,
                              height: 34,
                              decoration: BoxDecoration(
                                color: mint,
                                borderRadius: BorderRadius.circular(10),
                              ),
                              child: const Icon(
                                Icons.groups_outlined,
                                size: 18,
                                color: teal,
                              ),
                            ),
                            const SizedBox(width: 11),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    rows[i].str('title'),
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontSize: 14,
                                      fontWeight: FontWeight.w700,
                                      color: navy,
                                    ),
                                  ),
                                  if (rows[i].str('location').isNotEmpty) ...[
                                    const SizedBox(height: 2),
                                    Row(
                                      children: [
                                        const Icon(
                                          Icons.location_on_outlined,
                                          size: 12.5,
                                          color: muted,
                                        ),
                                        const SizedBox(width: 4),
                                        Expanded(
                                          child: Text(
                                            rows[i].str('location'),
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
                                  ],
                                ],
                              ),
                            ),
                            const SizedBox(width: 6),
                            const Icon(
                              Icons.chevron_right_rounded,
                              size: 19,
                              color: muted,
                            ),
                          ],
                        ),
                      ),
                    ),
                  ],
                ],
              ),
            );
          },
        ),
      ],
    );
  }
}

class _ExploreTile extends StatelessWidget {
  const _ExploreTile({
    required this.title,
    required this.subtitle,
    required this.icon,
    required this.iconBg,
    required this.iconColor,
    required this.onTap,
  });

  final String title;
  final String subtitle;
  final IconData icon;
  final Color iconBg;
  final Color iconColor;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Material(
    color: Colors.white,
    shape: RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(18),
      side: const BorderSide(color: edge),
    ),
    clipBehavior: Clip.antiAlias,
    child: InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Container(
                  width: 38,
                  height: 38,
                  decoration: BoxDecoration(
                    color: iconBg,
                    borderRadius: BorderRadius.circular(12),
                  ),
                  child: Icon(icon, size: 20, color: iconColor),
                ),
                const Spacer(),
                const Icon(
                  Icons.north_east_rounded,
                  color: muted,
                  size: 16,
                ),
              ],
            ),
            const SizedBox(height: 11),
            Text(
              title,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: Theme.of(context).textTheme.titleMedium?.copyWith(
                fontWeight: FontWeight.w700,
                fontSize: 14.5,
                color: navy,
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

class _CompactEmptyCard extends StatelessWidget {
  const _CompactEmptyCard({
    required this.icon,
    required this.title,
    required this.subtitle,
  });

  final IconData icon;
  final String title;
  final String subtitle;

  @override
  Widget build(BuildContext context) => Container(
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
          child: Icon(icon, size: 18, color: muted),
        ),
        const SizedBox(width: 12),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                title,
                style: const TextStyle(
                  fontSize: 13.5,
                  fontWeight: FontWeight.w700,
                  color: navy,
                ),
              ),
              const SizedBox(height: 2),
              Text(
                subtitle,
                style: const TextStyle(fontSize: 12, color: muted),
              ),
            ],
          ),
        ),
      ],
    ),
  );
}

class _ExploreCauseCard extends StatelessWidget {
  const _ExploreCauseCard({
    required this.cause,
    required this.index,
    required this.onTap,
  });

  final Json cause;
  final int index;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final slug = cause.str('slug').toLowerCase();
    final icon = switch (slug) {
      'children' => Icons.child_care_rounded,
      'disabled' || 'people-with-disabilities' => Icons.accessible_forward_rounded,
      'education' => Icons.school_rounded,
      'environment' => Icons.eco_rounded,
      'health' || 'healthcare' => Icons.health_and_safety_rounded,
      'elderly' || 'older-people' => Icons.elderly_rounded,
      'employment' => Icons.work_outline_rounded,
      _ => Icons.favorite_rounded,
    };
    final bg = const [
      Color(0xFFE5F0EA),
      Color(0xFFFCE9DF),
      Color(0xFFE8EEF7),
      Color(0xFFF6EED9),
    ][index % 4];
    final fg = const [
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
          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 11),
          child: Row(
            children: [
              Container(
                width: 30,
                height: 30,
                decoration: BoxDecoration(
                  color: bg,
                  borderRadius: BorderRadius.circular(9),
                ),
                child: Icon(icon, size: 16, color: fg),
              ),
              const SizedBox(width: 9),
              Expanded(
                child: Text(
                  cause.str('name'),
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    fontSize: 13,
                    fontWeight: FontWeight.w700,
                    color: navy,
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

class _ActivityFeature extends StatelessWidget {
  const _ActivityFeature({required this.api, required this.campaign});

  final GiveAidApi api;
  final Json campaign;

  @override
  Widget build(BuildContext context) {
    final start = dateLabel(campaign.str('startsAtUtc'));
    final end = dateLabel(campaign.str('endsAtUtc'));
    final date = end.isEmpty || end == start ? start : '$start – $end';
    final location = campaign.str('location');
    return Card(
      margin: const EdgeInsets.only(bottom: 10),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => showPage(
          context,
          CampaignDetail(api: api, slug: campaign.str('slug')),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (campaign.str('coverImageUrl').isNotEmpty)
              Cover(campaign.str('coverImageUrl'), api.base, height: 166),
            Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  if (date.isNotEmpty)
                    Row(
                      children: [
                        const Icon(
                          Icons.calendar_today_outlined,
                          color: _exploreAccent,
                          size: 16,
                        ),
                        const SizedBox(width: 7),
                        Flexible(
                          child: Text(
                            date,
                            style: const TextStyle(
                              color: _exploreAccent,
                              fontWeight: FontWeight.w700,
                            ),
                          ),
                        ),
                      ],
                    ),
                  const SizedBox(height: 6),
                  Text(
                    campaign.str('title'),
                    style: Theme.of(context).textTheme.titleLarge,
                  ),
                  if (location.isNotEmpty) ...[
                    const SizedBox(height: 4),
                    Text(location),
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

class NgoDirectoryPage extends StatelessWidget {
  const NgoDirectoryPage({super.key, required this.api});

  final GiveAidApi api;

  @override
  Widget build(BuildContext context) =>
      _DirectoryPage(api: api, directory: _Directory.ngos);
}

class CauseDirectoryPage extends StatelessWidget {
  const CauseDirectoryPage({super.key, required this.api});

  final GiveAidApi api;

  @override
  Widget build(BuildContext context) =>
      _DirectoryPage(api: api, directory: _Directory.causes);
}

class PartnersPage extends StatelessWidget {
  const PartnersPage({super.key, required this.api});

  final GiveAidApi api;

  @override
  Widget build(BuildContext context) =>
      _DirectoryPage(api: api, directory: _Directory.partners);
}

enum _Directory {
  ngos('Organisations', 'organisations', 'logoUrl', Icons.apartment_rounded),
  causes('Causes', 'causes', 'imageUrl', Icons.favorite_border),
  partners('Partners', 'partners', 'logoUrl', Icons.handshake_outlined);

  const _Directory(this.title, this.label, this.imageKey, this.icon);

  final String title;
  final String label;
  final String imageKey;
  final IconData icon;
}

class _DirectoryPage extends StatelessWidget {
  const _DirectoryPage({required this.api, required this.directory});

  final GiveAidApi api;
  final _Directory directory;

  @override
  Widget build(BuildContext context) => AppPage(
    title: directory.title,
    body: ResultList(
      searchHint: 'Search ${directory.label}',
      empty: 'No ${directory.label} match your search.',
      load: (page, search) => api.get(
        '/api/${directory.name}',
        query: {'page': '$page', if (search.isNotEmpty) 'search': search},
      ),
      row: (context, entry) {
        final description = entry.str('description').trim();
        return Card(
          margin: const EdgeInsets.only(bottom: 8),
          child: ListTile(
            contentPadding: const EdgeInsets.symmetric(
              horizontal: 14,
              vertical: 6,
            ),
            leading: _DirectoryMark(
              api: api,
              directory: directory,
              entry: entry,
            ),
            title: Text(entry.str('name')),
            subtitle: description.isEmpty
                ? null
                : Text(
                    description,
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                  ),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => showPage(
              context,
              directory == _Directory.partners
                  ? PartnerDetail(api: api, partner: entry)
                  : _DirectoryCampaigns(
                      api: api,
                      directory: directory,
                      entry: entry,
                    ),
            ),
          ),
        );
      },
    ),
  );
}

class _DirectoryMark extends StatelessWidget {
  const _DirectoryMark({
    required this.api,
    required this.directory,
    required this.entry,
  });

  final GiveAidApi api;
  final _Directory directory;
  final Json entry;

  @override
  Widget build(BuildContext context) {
    final image = webUri(api.base, entry.str(directory.imageKey));
    final fallback = Icon(directory.icon, size: 26, color: navy);
    return Container(
      width: 48,
      height: 48,
      padding: const EdgeInsets.all(7),
      decoration: BoxDecoration(
        color: _exploreBlue,
        borderRadius: BorderRadius.circular(13),
      ),
      child: image == null
          ? fallback
          : Image.network(
              image.toString(),
              fit: BoxFit.contain,
              errorBuilder: (_, _, _) => fallback,
            ),
    );
  }
}

class _DirectoryProfile extends StatelessWidget {
  const _DirectoryProfile({
    required this.api,
    required this.directory,
    required this.entry,
  });

  final GiveAidApi api;
  final _Directory directory;
  final Json entry;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final website = webUri(api.website, entry.str('websiteUrl'));
    final description = entry.str('description');
    final address = entry.str('address');
    return Panel(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          _DirectoryMark(api: api, directory: directory, entry: entry),
          const SizedBox(height: 12),
          Text(entry.str('name'), style: theme.textTheme.headlineMedium),
          if (description.isNotEmpty) ...[
            const SizedBox(height: 9),
            Text(description, style: theme.textTheme.bodyLarge),
          ],
          if (address.isNotEmpty) ...[
            const SizedBox(height: 9),
            Text(address, style: theme.textTheme.bodyMedium),
          ],
          if (website != null) ...[
            const SizedBox(height: 9),
            OutlinedButton.icon(
              onPressed: () => openExternal(context, website),
              icon: const Icon(Icons.open_in_new, size: 17),
              label: const Text('Visit website'),
            ),
          ],
        ],
      ),
    );
  }
}

class _DirectoryCampaigns extends StatelessWidget {
  const _DirectoryCampaigns({
    required this.api,
    required this.directory,
    required this.entry,
  });

  final GiveAidApi api;
  final _Directory directory;
  final Json entry;

  @override
  Widget build(BuildContext context) => AppPage(
    title: directory == _Directory.causes ? 'Cause' : 'Organisation',
    body: ResultList(
      header: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          _DirectoryProfile(api: api, directory: directory, entry: entry),
          const SectionTitle('Related campaigns'),
        ],
      ),
      searchHint: 'Search related campaigns',
      empty: 'No public campaigns match your search.',
      load: (page, search) => api.get(
        '/api/programmes',
        query: {
          'page': '$page',
          (directory == _Directory.causes ? 'causeId' : 'ngoId'): entry.str(
            'id',
          ),
          if (search.isNotEmpty) 'search': search,
        },
      ),
      row: (_, campaign) => CampaignCard(api: api, row: campaign),
    ),
  );
}

class PartnerDetail extends StatelessWidget {
  const PartnerDetail({super.key, required this.api, required this.partner});

  final GiveAidApi api;
  final Json partner;

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Partner',
    body: PageScroll(
      children: [
        _DirectoryProfile(
          api: api,
          directory: _Directory.partners,
          entry: partner,
        ),
      ],
    ),
  );
}
