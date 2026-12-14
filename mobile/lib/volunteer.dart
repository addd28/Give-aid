import 'package:file_selector/file_selector.dart';
import 'package:flutter/material.dart';

import 'account.dart';
import 'api.dart';
import 'campaign_picker.dart';
import 'feed.dart';
import 'member_records.dart';
import 'ui.dart';

String applicationStatus(String status) => switch (status) {
  'Screened' => 'Shortlisted',
  'InterviewScheduled' => 'Interview Scheduled',
  'Accepted' => 'Selected',
  'Rejected' => 'Not Selected',
  _ => statusLabel(status),
};

class OpeningsList extends StatelessWidget {
  const OpeningsList({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => ResultList(
    searchHint: 'Search volunteer openings',
    empty: 'There are no volunteer openings to show.',
    load: (page, search) => api.get(
      '/api/volunteer-opportunities',
      query: {
        'page': '$page',
        'pageSize': '12',
        if (search.isNotEmpty) 'search': search,
      },
    ),
    row: (context, row) => LinkTile(
      icon: Icons.groups_outlined,
      title: row.str('title'),
      subtitle: [
        row.str('location'),
        'Apply by ${dateLabel(row.str('deadlineUtc'))}',
      ].where((e) => e.isNotEmpty).join(' · '),
      onTap: () =>
          showPage(context, OpeningDetail(api: api, id: row.str('id'))),
    ),
  );
}

class OpeningDetail extends StatelessWidget {
  const OpeningDetail({super.key, required this.api, required this.id});
  final GiveAidApi api;
  final String id;

  Future<({Json opening, Json post})> load() async {
    final opening = await api.get('/api/volunteer-opportunities/$id');
    Json post = {};
    try {
      post = (await api.request('/api/posts/opening/$id')) as Json? ?? {};
    } on ApiFailure catch (error) {
      if (error.status != 404) rethrow;
    }
    return (opening: opening, post: post);
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Volunteer opening',
    actions: [
      IconButton(
        tooltip: 'Share opening',
        icon: const Icon(Icons.share_outlined),
        onPressed: () => shareLink(
          context,
          api.website.resolve('/volunteers/$id'),
          'GIVE-AID volunteer opening',
        ),
      ),
    ],
    body: AsyncContent(
      load: load,
      builder: (data) {
        final row = data.opening;
        final post = data.post;
        final content = post.object('content');
        final info = <String, String>{
          'Campaign': post.str('programmeTitle'),
          'Location': row.str('location'),
          'Time commitment': row.str('timeCommitment'),
          'Application deadline': dateLabel(row.str('deadlineUtc'), time: true),
          'Positions available': content.str('openings'),
        };
        return PageScroll(
          children: [
            if (content.str('coverImageUrl').isNotEmpty) ...[
              ClipRRect(
                borderRadius: BorderRadius.circular(18),
                child: Cover(content.str('coverImageUrl'), api.base),
              ),
              const SizedBox(height: 12),
            ],
            Align(
              alignment: Alignment.centerLeft,
              child: StatusTag(
                row.flag('canApply')
                    ? 'Applications open'
                    : 'Applications closed',
              ),
            ),
            const SizedBox(height: 8),
            Text(
              content.str('title', row.str('title')),
              style: Theme.of(context).textTheme.headlineMedium,
            ),
            const SizedBox(height: 12),
            for (final entry in info.entries.where((e) => e.value.isNotEmpty))
              Text('${entry.key}: ${entry.value}'),
            const SectionTitle('About the role'),
            Article(
              base: api.base,
              html: content.str('bodyHtml'),
              plain: row.str('description'),
            ),
            if (row.str('requirements').isNotEmpty ||
                content.str('requirements').isNotEmpty) ...[
              const SectionTitle('Requirements'),
              Text(content.str('requirements', row.str('requirements'))),
            ],
            if (content.str('benefits').isNotEmpty) ...[
              const SectionTitle('Benefits'),
              Text(content.str('benefits')),
            ],
            if (post.rows('partners').isNotEmpty) ...[
              const SizedBox(height: 20),
              SupportingPartnersSection(
                api: api,
                partners: post.rows('partners'),
              ),
            ],
            const SizedBox(height: 18),
            if (row.flag('canApply'))
              FilledButton(
                onPressed: () async {
                  if (await requireMember(context, api) && context.mounted) {
                    await showPage(context, ApplyPage(api: api, opening: row));
                  }
                },
                child: const Text('Apply now'),
              ),
          ],
        );
      },
    ),
  );
}

class ApplyPage extends StatefulWidget {
  const ApplyPage({super.key, required this.api, required this.opening});
  final GiveAidApi api;
  final Json opening;
  @override
  State<ApplyPage> createState() => _ApplyPageState();
}

class _ApplyPageState extends State<ApplyPage> {
  final form = GlobalKey<FormState>();
  late final name = TextEditingController(
    text: widget.api.user.str('fullName'),
  );
  late final email = TextEditingController(text: widget.api.user.str('email'));
  late final phone = TextEditingController(text: widget.api.user.str('phone'));
  final motivation = TextEditingController();
  XFile? cv;
  Object? error;
  bool busy = false;

  Future<void> pick() async {
    try {
      final picked = await openFile(
        acceptedTypeGroups: const [
          XTypeGroup(
            label: 'PDF',
            extensions: ['pdf'],
            mimeTypes: ['application/pdf'],
            uniformTypeIdentifiers: ['com.adobe.pdf'],
          ),
        ],
      );
      if (picked == null) return;
      final size = await picked.length();
      if (!mounted) return;
      setState(() {
        if (size == 0 ||
            size > 5 * 1024 * 1024 ||
            !picked.name.toLowerCase().endsWith('.pdf')) {
          error = 'Choose a PDF CV of up to 5 MB.';
          return;
        }
        cv = picked;
        error = null;
      });
    } catch (_) {
      if (mounted) {
        setState(() => error = 'The document picker could not open.');
      }
    }
  }

  Future<void> submit() async {
    if (busy || !form.currentState!.validate()) return;
    if (cv == null) {
      setState(() => error = 'Attach your CV before submitting.');
      return;
    }
    setState(() {
      busy = true;
      error = null;
    });
    try {
      final application = await widget.api.apply(widget.opening.str('id'), {
        'fullName': name.text.trim(),
        'email': email.text.trim(),
        'phone': phone.text.trim(),
        'motivation': motivation.text.trim(),
      }, cv!);
      if (!mounted) return;
      Navigator.of(context).pushReplacement(
        MaterialPageRoute(
          builder: (_) => ApplicationDetail(
            api: widget.api,
            id: application.str('id'),
            submitted: true,
          ),
        ),
      );
    } catch (failure) {
      if (mounted) setState(() => error = failure);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    for (final field in [name, email, phone, motivation]) {
      field.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Apply to volunteer',
    body: Form(
      key: form,
      child: PageScroll(
        children: [
          Text(
            widget.opening.str('title'),
            style: Theme.of(context).textTheme.headlineMedium,
          ),
          const SizedBox(height: 16),
          AppField('Full name', name),
          AppField('Email', email, max: 254, type: TextInputType.emailAddress),
          AppField('Phone', phone, max: 25, type: TextInputType.phone),
          AppField(
            'Why would you like to volunteer?',
            motivation,
            max: 4000,
            lines: 4,
          ),
          OutlinedButton.icon(
            onPressed: busy ? null : pick,
            icon: const Icon(Icons.attach_file),
            label: Text(cv?.name ?? 'Choose CV (PDF, up to 5 MB)'),
          ),
          const Padding(
            padding: EdgeInsets.symmetric(vertical: 8),
            child: Text('Your CV is visible to you and authorized recruiters.'),
          ),
          if (error != null) PageMessage('$error'),
          FilledButton(
            onPressed: busy ? null : submit,
            child: Text(busy ? 'Submitting…' : 'Submit application'),
          ),
        ],
      ),
    ),
  );
}

class ApplicationsPage extends StatelessWidget {
  const ApplicationsPage({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Volunteer Applications',
    body: MemberRecords(
      api: api,
      endpoint: '/api/applications',
      statuses: applicationStatuses,
      searchHint: null,
      empty: 'You have not submitted any applications.',
      row: (context, row) => LinkTile(
        icon: Icons.description_outlined,
        title: row.str('position'),
        subtitle: applicationStatus(row.str('status')),
        onTap: () =>
            showPage(context, ApplicationDetail(api: api, id: row.str('id'))),
      ),
    ),
  );
}

class ApplicationDetail extends StatelessWidget {
  const ApplicationDetail({
    super.key,
    required this.api,
    required this.id,
    this.submitted = false,
  });
  final GiveAidApi api;
  final String id;
  final bool submitted;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Application',
    body: AsyncContent<Json>(
      load: () => api.get('/api/applications/$id', member: true),
      builder: (row) {
        final interview = row.object('interview');
        final online = interview.str('mode').toLowerCase() == 'online';
        final url = online
            ? webUri(api.website, interview.str('location'))
            : null;
        return PageScroll(
          children: [
            if (submitted)
              const Panel(
                child: Text(
                  'Application received. Check this page for updates.',
                ),
              ),
            Text(
              row.str('position'),
              style: Theme.of(context).textTheme.headlineMedium,
            ),
            const SizedBox(height: 8),
            Align(
              alignment: Alignment.centerLeft,
              child: StatusTag(applicationStatus(row.str('status'))),
            ),
            const SectionTitle('Your submission'),
            Panel(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(row.str('fullName')),
                  Text(row.str('email')),
                  Text(row.str('phone')),
                  const SizedBox(height: 8),
                  Text(row.str('motivation')),
                  const SizedBox(height: 12),
                  _ApplicationCvButton(api: api, id: id),
                ],
              ),
            ),
            const SectionTitle('Interview'),
            if (interview.isEmpty)
              const PageMessage('No interview has been scheduled.'),
            if (interview.isNotEmpty)
              Panel(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (interview.flag('isCancelled'))
                      const StatusTag('Interview canceled'),
                    Text(
                      dateLabel(interview.str('startsAtUtc'), time: true),
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    Text(interview.str('mode')),
                    if (url == null) Text(interview.str('location')),
                    if (url != null && !interview.flag('isCancelled'))
                      TextButton(
                        onPressed: () => openExternal(context, url),
                        child: const Text('Open interview link'),
                      ),
                    if (interview.str('durationMinutes').isNotEmpty)
                      Text('${interview.str('durationMinutes')} minutes'),
                    Text(interview.str('contact')),
                    Text(interview.str('instructions')),
                  ],
                ),
              ),
          ],
        );
      },
    ),
  );
}

class RegisterInterest extends StatefulWidget {
  const RegisterInterest({
    super.key,
    required this.api,
    required this.programme,
  });
  final GiveAidApi api;
  final Json programme;
  @override
  State<RegisterInterest> createState() => _RegisterInterestState();
}

class _RegisterInterestState extends State<RegisterInterest> {
  final message = TextEditingController();
  late final Future<Json> previous = widget.api.get(
    '/api/registrations',
    member: true,
    query: {'programmeId': widget.programme.str('id')},
  );
  bool busy = false;
  Object? error;

  Future<void> submit(Json? row) async {
    if (busy) return;
    setState(() {
      busy = true;
      error = null;
    });
    try {
      final current = await widget.api.get(
        '/api/programmes/${Uri.encodeComponent(widget.programme.str('slug'))}',
      );
      if (!canJoinActivity(current)) {
        throw const ApiFailure(
          'This activity is no longer accepting registrations.',
        );
      }
      await widget.api.request(
        '/api/registrations',
        method: 'POST',
        member: true,
        body: {
          'programmeId': int.parse(widget.programme.str('id')),
          'message': message.text.trim(),
          if (row != null) 'rowVersion': row.str('rowVersion'),
        },
      );
      if (!mounted) return;
      Navigator.of(context).pushReplacement(
        MaterialPageRoute(builder: (_) => ActivitiesPage(api: widget.api)),
      );
    } catch (failure) {
      if (mounted) setState(() => error = failure);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    message.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Register your interest',
    body: AsyncContent<Json>(
      load: () => previous,
      builder: (data) {
        final matches = data
            .rows('items')
            .where(
              (row) => row.str('programmeId') == widget.programme.str('id'),
            );
        final row = matches.firstOrNull;
        return PageScroll(
          children: [
            Text(
              widget.programme.str('title'),
              style: Theme.of(context).textTheme.headlineMedium,
            ),
            const SizedBox(height: 16),
            if (row != null && !row.flag('canReapply'))
              LinkTile(
                icon: Icons.event_available,
                title: 'Your registration',
                subtitle: row.str('status'),
                onTap: () => showPage(
                  context,
                  ActivityDetail(api: widget.api, id: row.str('id')),
                ),
              ),
            if (row == null || row.flag('canReapply')) ...[
              AppField(
                'Message (optional)',
                message,
                lines: 3,
                max: 500,
                requiredField: false,
              ),
              if (error != null) PageMessage('$error'),
              FilledButton(
                onPressed: busy ? null : () => submit(row),
                child: Text(busy ? 'Sending…' : 'Send registration'),
              ),
            ],
          ],
        );
      },
    ),
  );
}

class ActivitiesPage extends StatefulWidget {
  const ActivitiesPage({super.key, required this.api});
  final GiveAidApi api;
  @override
  State<ActivitiesPage> createState() => _ActivitiesPageState();
}

class _ActivitiesPageState extends State<ActivitiesPage> {
  int revision = 0;
  Future<void> open(Widget page) async {
    await showPage(context, page);
    if (mounted) setState(() => revision++);
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'My Activities',
    actions: [
      IconButton(
        tooltip: 'Register Your Interest',
        icon: const Icon(Icons.add),
        onPressed: () => open(ActivityPicker(api: widget.api)),
      ),
    ],
    body: MemberRecords(
      api: widget.api,
      revision: revision,
      endpoint: '/api/registrations',
      statuses: registrationStatuses,
      searchHint: 'Search your activities',
      empty: 'You have not registered for an activity.',
      row: (context, row) => LinkTile(
        icon: Icons.event_available_outlined,
        title: row.str('programmeTitle'),
        subtitle:
            '${registrationStatuses[row.str('status')] ?? row.str('status')} · ${dateLabel(row.str('registeredAtUtc'))}',
        onTap: () => open(ActivityDetail(api: widget.api, id: row.str('id'))),
      ),
    ),
  );
}

class ActivityPicker extends StatelessWidget {
  const ActivityPicker({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Register Your Interest',
    body: EligibleCampaignPicker(
      api: api,
      onSelected: (row) async {
        try {
          final current = await api.get(
            '/api/programmes/${Uri.encodeComponent(row.str('slug'))}',
          );
          if (!context.mounted) return;
          if (!canJoinActivity(current)) {
            notice(
              context,
              'This activity is no longer accepting registrations.',
            );
            return;
          }
          await showPage(
            context,
            RegisterInterest(api: api, programme: current),
          );
        } catch (failure) {
          if (context.mounted) notice(context, failure);
        }
      },
    ),
  );
}

class _ApplicationCvButton extends StatefulWidget {
  const _ApplicationCvButton({required this.api, required this.id});
  final GiveAidApi api;
  final String id;
  @override
  State<_ApplicationCvButton> createState() => _ApplicationCvButtonState();
}

class _ApplicationCvButtonState extends State<_ApplicationCvButton> {
  bool busy = false;
  Future<void> open() async {
    if (busy) return;
    setState(() => busy = true);
    try {
      final cv = await widget.api.applicationCv(widget.id);
      if (mounted) await shareFile(context, cv.file, name: cv.name);
    } catch (failure) {
      if (mounted) notice(context, failure);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
    onPressed: busy ? null : open,
    icon: const Icon(Icons.description_outlined),
    label: Text(busy ? 'Loading CV…' : 'Open or Save CV'),
  );
}

class ActivityDetail extends StatefulWidget {
  const ActivityDetail({super.key, required this.api, required this.id});
  final GiveAidApi api;
  final String id;
  @override
  State<ActivityDetail> createState() => _ActivityDetailState();
}

class _ActivityDetailState extends State<ActivityDetail> {
  int revision = 0;
  bool busy = false;
  String get path => '/api/registrations/${widget.id}';
  Future<void> cancel(Json row) async {
    if (busy) return;
    setState(() => busy = true);
    try {
      await widget.api.request(
        '$path/cancel',
        method: 'POST',
        body: {'rowVersion': row.str('rowVersion')},
        member: true,
      );
      if (mounted) setState(() => revision++);
    } catch (failure) {
      if (mounted) notice(context, failure);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Activity registration',
    body: AsyncContent<Json>(
      key: ValueKey(revision),
      load: () => widget.api.get(path, member: true),
      builder: (row) => PageScroll(
        children: [
          Text(
            row.str('programmeTitle'),
            style: Theme.of(context).textTheme.headlineMedium,
          ),
          StatusTag(
            registrationStatuses[row.str('status')] ?? row.str('status'),
          ),
          Text(dateLabel(row.str('registeredAtUtc'), time: true)),
          if (row.str('reviewedAtUtc').isNotEmpty)
            Text('Reviewed ${dateLabel(row.str('reviewedAtUtc'), time: true)}'),
          if (row.str('message').isNotEmpty)
            Panel(child: Text(row.str('message'))),
          if (row.flag('canCancel'))
            OutlinedButton(
              onPressed: busy ? null : () => cancel(row),
              child: const Text('Cancel registration'),
            ),
          if (row.str('programmeSlug').isNotEmpty)
            TextButton.icon(
              onPressed: () => openExternal(
                context,
                widget.api.website.resolve(
                  '/programmes/${Uri.encodeComponent(row.str('programmeSlug'))}',
                ),
              ),
              icon: const Icon(Icons.open_in_new),
              label: const Text('View campaign'),
            ),
          if (row.flag('canReapply'))
            FilledButton(
              onPressed: busy
                  ? null
                  : () async {
                      try {
                        final campaign = await widget.api.get(
                          '/api/programmes/${Uri.encodeComponent(row.str('programmeSlug'))}',
                        );
                        if (!context.mounted) return;
                        if (!canJoinActivity(campaign)) {
                          notice(
                            context,
                            'This activity is no longer accepting registrations.',
                          );
                          return;
                        }
                        await showPage(
                          context,
                          RegisterInterest(
                            api: widget.api,
                            programme: campaign,
                          ),
                        );
                        if (mounted) setState(() => revision++);
                      } catch (failure) {
                        if (context.mounted) notice(context, failure);
                      }
                    },
              child: const Text('Register again'),
            ),
        ],
      ),
    ),
  );
}
