import 'package:flutter/material.dart';

import 'api.dart';
import 'discover.dart';
import 'explore.dart';
import 'ui.dart';
import 'volunteer.dart';

enum _PostFilter {
  all('All posts', '', Icons.grid_view_rounded),
  article('Articles', 'Article', Icons.article_outlined),
  campaign('Campaign updates', 'CampaignUpdate', Icons.campaign_outlined),
  volunteer('Volunteer openings', 'VolunteerOpening', Icons.groups_outlined);

  const _PostFilter(this.label, this.kind, this.icon);
  final String label;
  final String kind;
  final IconData icon;
}

class NewsFeed extends StatefulWidget {
  const NewsFeed({super.key, required this.api});

  final GiveAidApi api;

  @override
  State<NewsFeed> createState() => _NewsFeedState();
}

class _NewsFeedState extends State<NewsFeed> {
  _PostFilter filter = _PostFilter.all;

  @override
  Widget build(BuildContext context) => ResultList(
    queryKey: filter,
    header: Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: LayoutBuilder(
        builder: (context, constraints) {
          const gap = 8.0;
          final tileWidth = (constraints.maxWidth - gap) / 2;
          return Wrap(
            spacing: gap,
            runSpacing: gap,
            children: [
              for (final option in _PostFilter.values)
                SizedBox(
                  width: tileWidth,
                  child: ChoiceChip(
                    avatar: Icon(
                      option.icon,
                      size: 15,
                      color: option == filter ? const Color(0xFFFAF7F0) : teal,
                    ),
                    label: SizedBox(
                      width: double.infinity,
                      child: Text(
                        option.label,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                      ),
                    ),
                    selected: option == filter,
                    showCheckmark: false,
                    selectedColor: teal,
                    backgroundColor: Colors.white,
                    side: BorderSide(color: option == filter ? teal : edge),
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(13),
                    ),
                    padding: const EdgeInsets.symmetric(
                      horizontal: 8,
                      vertical: 8,
                    ),
                    labelPadding: const EdgeInsets.only(left: 4, right: 2),
                    labelStyle: TextStyle(
                      fontSize: 12.5,
                      fontWeight: FontWeight.w600,
                      color: option == filter ? const Color(0xFFFAF7F0) : ink,
                    ),
                    materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
                    onSelected: (_) => setState(() => filter = option),
                  ),
                ),
            ],
          );
        },
      ),
    ),
    searchHint: 'Search post titles',
    empty: filter == _PostFilter.all
        ? 'No published posts match this view.'
        : 'No ${filter.label.toLowerCase()} match this view.',
    load: (page, search) => widget.api.get(
      '/api/posts',
      query: {
        'page': '$page',
        'pageSize': '12',
        if (filter.kind.isNotEmpty) 'kind': filter.kind,
        if (search.isNotEmpty) 'search': search,
      },
    ),
    row: (context, post) => _PostCard(api: widget.api, post: post),
  );
}

Future<void> openNewsPost(
  BuildContext context,
  GiveAidApi api,
  Json post,
) async {
  final opening = post.str('openingId');
  if (post.str('kind') == 'VolunteerOpening' && opening.isNotEmpty) {
    await showPage(context, OpeningDetail(api: api, id: opening));
    return;
  }
  await showPage(context, PostDetail(api: api, id: post.str('id')));
}

(String label, IconData icon, Color bg, Color fg, Color accent) _kindStyle(
  String kind,
) => switch (kind) {
  'CampaignUpdate' => (
    'Campaign update',
    Icons.campaign_outlined,
    const Color(0xFFFBEDE5),
    const Color(0xFF9C4F2D),
    peach,
  ),
  'VolunteerOpening' => (
    'Volunteer opening',
    Icons.groups_outlined,
    mint,
    navy,
    teal,
  ),
  _ => (
    'Article',
    Icons.article_outlined,
    const Color(0xFFEAF0EC),
    const Color(0xFF395B4E),
    const Color(0xFF52796B),
  ),
};

class _PostCard extends StatelessWidget {
  const _PostCard({required this.api, required this.post});

  final GiveAidApi api;
  final Json post;

  @override
  Widget build(BuildContext context) {
    final content = post.object('content');
    final kind = post.str('kind');
    final (_, _, _, _, accent) = _kindStyle(kind);
    final title = content.str('title', 'Post');
    final cover = content.str('coverImageUrl');
    final summary = content.str('summary');
    final programme = post.str('programmeTitle');
    final partners = post.rows('partners');
    final date = dateLabel(post.str('publishedAtUtc'));
    final isOpening = kind == 'VolunteerOpening';
    final location = content.str('location');
    final commitment = content.str('timeCommitment');
    final openings = content.str('openings');
    final showVolunteerMeta =
        isOpening &&
        (location.isNotEmpty || commitment.isNotEmpty || openings.isNotEmpty);
    final uri = _publicPostUri(api, post);

    return Card(
      margin: const EdgeInsets.only(bottom: 16),
      clipBehavior: Clip.antiAlias,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          InkWell(
            onTap: () => openNewsPost(context, api, post),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (cover.isNotEmpty)
                  AspectRatio(
                    aspectRatio: 16 / 9,
                    child: Cover(cover, api.base, height: 196),
                  )
                else
                  Container(height: 5, color: accent),
                Padding(
                  padding: const EdgeInsets.fromLTRB(16, 14, 16, 12),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Wrap(
                        spacing: 8,
                        runSpacing: 6,
                        crossAxisAlignment: WrapCrossAlignment.center,
                        children: [
                          _KindPill(kind: kind),
                          if (isOpening)
                            _OpeningStatusPill(open: post.flag('canApply')),
                        ],
                      ),
                      if (programme.isNotEmpty) ...[
                        const SizedBox(height: 10),
                        Row(
                          children: [
                            const Icon(
                              Icons.volunteer_activism_outlined,
                              size: 14,
                              color: teal,
                            ),
                            const SizedBox(width: 6),
                            Expanded(
                              child: Text(
                                programme,
                                maxLines: 1,
                                overflow: TextOverflow.ellipsis,
                                style: const TextStyle(
                                  fontSize: 12.5,
                                  fontWeight: FontWeight.w600,
                                  color: muted,
                                ),
                              ),
                            ),
                          ],
                        ),
                      ],
                      const SizedBox(height: 8),
                      Text(
                        title,
                        maxLines: 3,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.titleLarge?.copyWith(
                          fontSize: 19,
                          height: 1.25,
                          color: navy,
                        ),
                      ),
                      if (summary.isNotEmpty) ...[
                        const SizedBox(height: 8),
                        Text(
                          summary,
                          maxLines: 3,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            fontSize: 13.5,
                            height: 1.5,
                            color: muted,
                          ),
                        ),
                      ],
                      if (showVolunteerMeta) ...[
                        const SizedBox(height: 12),
                        DecoratedBox(
                          decoration: BoxDecoration(
                            color: canvas,
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: edge),
                          ),
                          child: Padding(
                            padding: const EdgeInsets.symmetric(
                              horizontal: 12,
                              vertical: 10,
                            ),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                if (location.isNotEmpty)
                                  _MiniInfoRow(
                                    icon: Icons.location_on_outlined,
                                    text: location,
                                  ),
                                if (commitment.isNotEmpty) ...[
                                  if (location.isNotEmpty)
                                    const SizedBox(height: 5),
                                  _MiniInfoRow(
                                    icon: Icons.schedule_outlined,
                                    text: commitment,
                                  ),
                                ],
                                if (openings.isNotEmpty) ...[
                                  if (location.isNotEmpty ||
                                      commitment.isNotEmpty)
                                    const SizedBox(height: 5),
                                  _MiniInfoRow(
                                    icon: Icons.groups_outlined,
                                    text:
                                        '$openings ${openings == '1' ? 'opening' : 'openings'}',
                                  ),
                                ],
                              ],
                            ),
                          ),
                        ),
                      ],
                      if (partners.isNotEmpty) ...[
                        const SizedBox(height: 10),
                        Wrap(
                          spacing: 6,
                          runSpacing: 6,
                          children: [
                            for (final partner in partners.take(2))
                              _PostPartnerTag(name: partner.str('name')),
                            if (partners.length > 2)
                              _PostPartnerTag(
                                name: '+${partners.length - 2}',
                                compact: true,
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
          const Divider(height: 1, color: edge),
          Padding(
            padding: const EdgeInsets.fromLTRB(14, 6, 8, 6),
            child: Row(
              children: [
                if (date.isNotEmpty) ...[
                  const Icon(
                    Icons.calendar_today_outlined,
                    size: 13,
                    color: muted,
                  ),
                  const SizedBox(width: 6),
                  Expanded(
                    child: Text(
                      date,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontSize: 12, color: muted),
                    ),
                  ),
                ] else
                  const Spacer(),
                Flexible(
                  flex: date.isEmpty ? 0 : 1,
                  child: TextButton(
                    onPressed: () => openNewsPost(context, api, post),
                    style: TextButton.styleFrom(
                      foregroundColor: teal,
                      padding: const EdgeInsets.symmetric(
                        horizontal: 8,
                        vertical: 6,
                      ),
                      minimumSize: const Size(0, 36),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Flexible(
                          child: Text(
                            isOpening ? 'View opening' : 'Read article',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                          ),
                        ),
                        const SizedBox(width: 4),
                        const Icon(Icons.arrow_forward_rounded, size: 15),
                      ],
                    ),
                  ),
                ),
                if (uri != null) _SharePost(uri: uri, title: title),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _KindPill extends StatelessWidget {
  const _KindPill({required this.kind});

  final String kind;

  @override
  Widget build(BuildContext context) {
    final (label, icon, bg, fg, _) = _kindStyle(kind);
    return DecoratedBox(
      decoration: BoxDecoration(
        color: bg,
        borderRadius: BorderRadius.circular(999),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 13, color: fg),
            const SizedBox(width: 5),
            Text(
              label,
              style: TextStyle(
                fontSize: 11.5,
                fontWeight: FontWeight.w700,
                color: fg,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _OpeningStatusPill extends StatelessWidget {
  const _OpeningStatusPill({required this.open});

  final bool open;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      color: open ? const Color(0xFFE4F4EA) : const Color(0xFFF3ECE8),
      borderRadius: BorderRadius.circular(999),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 6,
            height: 6,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              color: open ? const Color(0xFF23704B) : const Color(0xFF9C4F2D),
            ),
          ),
          const SizedBox(width: 5),
          Text(
            open ? 'Applications open' : 'Applications closed',
            style: TextStyle(
              fontSize: 11.5,
              fontWeight: FontWeight.w600,
              color: open ? const Color(0xFF1F5D40) : const Color(0xFF7B4A38),
            ),
          ),
        ],
      ),
    ),
  );
}

class _MiniInfoRow extends StatelessWidget {
  const _MiniInfoRow({required this.icon, required this.text});

  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) => Row(
    children: [
      Icon(icon, size: 14, color: teal),
      const SizedBox(width: 7),
      Expanded(
        child: Text(
          text,
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
          style: const TextStyle(fontSize: 12.5, color: ink),
        ),
      ),
    ],
  );
}

class PostDetail extends StatelessWidget {
  const PostDetail({super.key, required this.api, required this.id});

  final GiveAidApi api;
  final String id;

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'News',
    body: AsyncContent<Json>(
      load: () => api.get('/api/posts/${Uri.encodeComponent(id)}'),
      builder: (post) {
        final content = post.object('content');
        final title = content.str('title', 'Post');
        final summary = content.str('summary');
        final programmeTitle = post.str('programmeTitle');
        final programmeSlug = post.str('programmeSlug');
        final opening = post.str('openingId');
        final date = dateLabel(post.str('publishedAtUtc'));
        final uri = _publicPostUri(api, post);
        final cover = content.str('coverImageUrl');
        return PageScroll(
          children: [
            Wrap(
              spacing: 8,
              runSpacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                _KindPill(kind: post.str('kind')),
                if (date.isNotEmpty)
                  Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      const Icon(
                        Icons.calendar_today_outlined,
                        size: 13,
                        color: muted,
                      ),
                      const SizedBox(width: 5),
                      Text(
                        date,
                        style: const TextStyle(fontSize: 12.5, color: muted),
                      ),
                    ],
                  ),
              ],
            ),
            const SizedBox(height: 12),
            Text(title, style: Theme.of(context).textTheme.headlineMedium),
            if (summary.isNotEmpty) ...[
              const SizedBox(height: 8),
              Text(
                summary,
                style: Theme.of(context).textTheme.bodyLarge?.copyWith(
                  color: muted,
                  height: 1.5,
                ),
              ),
            ],
            if (programmeSlug.isNotEmpty || uri != null) ...[
              const SizedBox(height: 10),
              Row(
                children: [
                  if (programmeSlug.isNotEmpty)
                    Expanded(
                      child: InkWell(
                        borderRadius: BorderRadius.circular(10),
                        onTap: () => showPage(
                          context,
                          CampaignDetail(api: api, slug: programmeSlug),
                        ),
                        child: Padding(
                          padding: const EdgeInsets.symmetric(vertical: 4),
                          child: Row(
                            children: [
                              const Icon(
                                Icons.volunteer_activism_outlined,
                                size: 15,
                                color: teal,
                              ),
                              const SizedBox(width: 6),
                              Expanded(
                                child: Text(
                                  programmeTitle.isEmpty
                                      ? 'View campaign'
                                      : programmeTitle,
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(
                                    fontSize: 13,
                                    fontWeight: FontWeight.w700,
                                    color: teal,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                    )
                  else
                    const Spacer(),
                  if (uri != null) _SharePost(uri: uri, title: title),
                ],
              ),
            ],
            const SizedBox(height: 14),
            if (cover.isNotEmpty) ...[
              ClipRRect(
                borderRadius: BorderRadius.circular(18),
                child: AspectRatio(
                  aspectRatio: 16 / 9,
                  child: Cover(cover, api.base, height: 220),
                ),
              ),
              const SizedBox(height: 18),
            ],
            Article(
              base: api.base,
              html: content.str('bodyHtml'),
              plain: summary,
            ),
            if (content.object('budgetPlan').rows('items').isNotEmpty) ...[
              const SizedBox(height: 20),
              BudgetPlanTimelineSection(plan: content.object('budgetPlan')),
            ],
            if (post.rows('partners').isNotEmpty) ...[
              const SizedBox(height: 22),
              SupportingPartnersSection(
                api: api,
                partners: post.rows('partners'),
              ),
            ],
            if (opening.isNotEmpty) ...[
              const SizedBox(height: 20),
              FilledButton(
                onPressed: () =>
                    showPage(context, OpeningDetail(api: api, id: opening)),
                child: const Text('View volunteer opening'),
              ),
            ],
            if (programmeSlug.isNotEmpty) ...[
              const SizedBox(height: 16),
              LinkTile(
                icon: Icons.volunteer_activism_outlined,
                title: 'View campaign',
                subtitle: programmeTitle.isEmpty ? null : programmeTitle,
                onTap: () => showPage(
                  context,
                  CampaignDetail(api: api, slug: programmeSlug),
                ),
              ),
            ],
          ],
        );
      },
    ),
  );
}

class _SharePost extends StatelessWidget {
  const _SharePost({required this.uri, required this.title});

  final Uri uri;
  final String title;

  @override
  Widget build(BuildContext context) => IconButton(
    tooltip: 'Share post',
    icon: const Icon(Icons.share_outlined, size: 20, color: muted),
    onPressed: () => shareLink(context, uri, title),
  );
}

Uri? _publicPostUri(GiveAidApi api, Json post) {
  final uri = webUri(api.website, post.str('publicPath'));
  return uri != null && uri.origin == api.website.origin ? uri : null;
}

class _PostPartnerTag extends StatelessWidget {
  const _PostPartnerTag({required this.name, this.compact = false});

  final String name;
  final bool compact;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      color: canvas,
      borderRadius: BorderRadius.circular(999),
      border: Border.all(color: edge),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 4),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (!compact) ...[
            const Icon(Icons.handshake_outlined, size: 13, color: teal),
            const SizedBox(width: 5),
          ],
          Flexible(
            child: Text(
              name,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: TextStyle(
                fontSize: 11.5,
                fontWeight: FontWeight.w600,
                color: compact ? muted : navy,
              ),
            ),
          ),
        ],
      ),
    ),
  );
}

class SupportingPartnersSection extends StatelessWidget {
  const SupportingPartnersSection({
    super.key,
    required this.api,
    required this.partners,
  });

  final GiveAidApi api;
  final List<Json> partners;

  String _monogram(String name) {
    final cleaned = name.replaceFirst(RegExp(r'^\[[^\]]+\]\s*'), '').trim();
    final words = cleaned.split(RegExp(r'\s+')).where((w) => w.isNotEmpty);
    final chars = words.take(2).map((w) => w.characters.first).join();
    return chars.isEmpty ? 'GA' : chars.toUpperCase();
  }

  @override
  Widget build(BuildContext context) => Column(
    crossAxisAlignment: CrossAxisAlignment.stretch,
    children: [
      const Divider(color: edge),
      const SizedBox(height: 12),
      const Row(
        children: [
          Icon(Icons.handshake_outlined, size: 16, color: teal),
          SizedBox(width: 7),
          Text(
            'SUPPORTING PARTNERS',
            style: TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.w700,
              letterSpacing: 0.9,
              color: navy,
            ),
          ),
        ],
      ),
      const SizedBox(height: 12),
      for (final partner in partners) ...[
        _SupportingPartnerCard(
          partner: partner,
          api: api,
          monogram: _monogram(partner.str('name')),
        ),
        const SizedBox(height: 10),
      ],
    ],
  );
}

class _SupportingPartnerCard extends StatelessWidget {
  const _SupportingPartnerCard({
    required this.partner,
    required this.api,
    required this.monogram,
  });

  final Json partner;
  final GiveAidApi api;
  final String monogram;

  @override
  Widget build(BuildContext context) {
    final name = partner.str('name');
    final desc = partner.str('description');
    final logo = webUri(api.base, partner.str('logoUrl'));
    final website = webUri(api.website, partner.str('websiteUrl'));
    final avatarFallback = DecoratedBox(
      decoration: BoxDecoration(
        color: mint,
        borderRadius: BorderRadius.circular(11),
      ),
      child: Center(
        child: Text(
          monogram,
          style: const TextStyle(
            color: navy,
            fontSize: 13,
            fontWeight: FontWeight.w800,
          ),
        ),
      ),
    );
    return Card(
      margin: EdgeInsets.zero,
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => showPage(context, PartnerDetail(api: api, partner: partner)),
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  SizedBox.square(
                    dimension: 40,
                    child: ClipRRect(
                      borderRadius: BorderRadius.circular(11),
                      child:
                          logo == null || logo.path.toLowerCase().endsWith('.svg')
                          ? avatarFallback
                          : Image.network(
                              '$logo',
                              fit: BoxFit.contain,
                              errorBuilder: (_, _, _) => avatarFallback,
                            ),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          name,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: Theme.of(context).textTheme.titleMedium
                              ?.copyWith(color: navy, fontSize: 15),
                        ),
                        const Text(
                          'Partner',
                          style: TextStyle(fontSize: 11.5, color: muted),
                        ),
                      ],
                    ),
                  ),
                  if (website != null)
                    IconButton(
                      tooltip: 'Visit $name website',
                      icon: const Icon(
                        Icons.open_in_new_rounded,
                        size: 18,
                        color: teal,
                      ),
                      onPressed: () => openExternal(context, website),
                    ),
                ],
              ),
              if (desc.isNotEmpty) ...[
                const SizedBox(height: 8),
                Text(
                  desc,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    fontSize: 13,
                    height: 1.45,
                    color: muted,
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
