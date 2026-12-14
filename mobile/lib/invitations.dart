import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import 'api.dart';
import 'campaign_picker.dart';
import 'ui.dart';

class InvitationsPage extends StatelessWidget {
  const InvitationsPage({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Invite a Friend',
    body: EligibleCampaignPicker(
      api: api,
      invitations: true,
      header: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const SectionTitle('Share Give-AID'),
          const Text(
            'Invite friends to discover Give-AID and community activities.',
          ),
          const SizedBox(height: 12),
          Wrap(
            spacing: 8,
            children: [
              OutlinedButton.icon(
                onPressed: () =>
                    shareLink(context, api.website.resolve('/'), 'Give-AID'),
                icon: const Icon(Icons.share_outlined),
                label: const Text('Share Give-AID'),
              ),
              TextButton.icon(
                onPressed: () => _copyLink(context, api.website.resolve('/')),
                icon: const Icon(Icons.copy_outlined),
                label: const Text('Copy link'),
              ),
            ],
          ),
          const SectionTitle('Choose a Campaign to Share'),
        ],
      ),
      onSelected: (row) => showPage<void>(
        context,
        CampaignInvitation(api: api, slug: row.str('slug')),
      ),
    ),
  );
}

Future<void> _copyLink(BuildContext context, Uri uri) async {
  await Clipboard.setData(ClipboardData(text: '$uri'));
  if (context.mounted) notice(context, 'Link copied.');
}

class CampaignInvitation extends StatefulWidget {
  const CampaignInvitation({super.key, required this.api, required this.slug});
  final GiveAidApi api;
  final String slug;
  @override
  State<CampaignInvitation> createState() => _CampaignInvitationState();
}

class _CampaignInvitationState extends State<CampaignInvitation> {
  bool busy = false;
  String? issue;

  Future<void> share({bool copy = false}) async {
    if (busy) return;
    setState(() {
      busy = true;
      issue = null;
    });
    try {
      // Recheck on every action, even if this page was left open past closing time.
      final current = await widget.api.get(
        '/api/programmes/${Uri.encodeComponent(widget.slug)}',
      );
      if (!mounted) return;
      if (!canInviteCampaign(current)) {
        setState(
          () => issue = 'This campaign is no longer open for donation invitations. Please choose another campaign.',
        );
        return;
      }
      final link = widget.api.website.resolve(
        '/programmes/${Uri.encodeComponent(current.str('slug'))}',
      );
      if (copy) {
        await _copyLink(context, link);
      } else {
        await shareLink(context, link, current.str('title'));
      }
    } catch (failure) {
      if (mounted) setState(() => issue = '$failure');
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Share Campaign',
    body: AsyncContent<Json>(
      load: () =>
          widget.api.get('/api/programmes/${Uri.encodeComponent(widget.slug)}'),
      builder: (row) => PageScroll(
        children: [
          Text(
            row.str('title'),
            style: Theme.of(context).textTheme.headlineMedium,
          ),
          const SizedBox(height: 12),
          if (!canInviteCampaign(row))
            const PageMessage(
              'This campaign is not currently open for donation invitations.',
            )
          else ...[
            const Text(
              'Choose Gmail or another app from the share menu, then select your recipient.',
            ),
            const SizedBox(height: 16),
            FilledButton.icon(
              onPressed: busy ? null : share,
              icon: const Icon(Icons.share_outlined),
              label: Text(busy ? 'Checking…' : 'Share campaign'),
            ),
            TextButton.icon(
              onPressed: busy ? null : () => share(copy: true),
              icon: const Icon(Icons.copy_outlined),
              label: const Text('Copy campaign link'),
            ),
          ],
          if (issue != null) PageMessage(issue!),
        ],
      ),
    ),
  );
}
