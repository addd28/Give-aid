import 'package:flutter/material.dart';

import 'api.dart';
import 'donations.dart';
import 'invitations.dart';
import 'member_records.dart';
import 'profile.dart';
import 'support_conversation.dart';
import 'support_ui.dart';
import 'ui.dart';
import 'volunteer.dart';

export 'profile.dart' show ProfilePage;

Future<bool> requireMember(BuildContext context, GiveAidApi api) async {
  if (api.signedIn) return true;
  await showPage<bool>(context, AuthPage(api: api));
  return api.signedIn;
}

class AccountTab extends StatelessWidget {
  const AccountTab({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: api,
    builder: (context, _) => PageScroll(
      children: [
        if (!api.ready) const Center(child: CircularProgressIndicator()),
        if (api.ready && !api.signedIn) ...[
          Text(
            'Your GIVE-AID account',
            style: Theme.of(context).textTheme.headlineMedium,
          ),
          const SizedBox(height: 8),
          const Text(
            'Sign in to manage your donations, activities and volunteer applications.',
          ),
          const SizedBox(height: 18),
          FilledButton(
            onPressed: () => showPage(context, AuthPage(api: api)),
            child: const Text('Sign in'),
          ),
          OutlinedButton(
            onPressed: () =>
                showPage(context, AuthPage(api: api, register: true)),
            child: const Text('Create account'),
          ),
        ],
        if (api.signedIn) ...[
          ProfileIdentity(user: api.user),
          const SectionTitle('Your activity'),
          LinkTile(
            icon: Icons.person_outline,
            title: 'My Profile',
            onTap: () => showPage(context, ProfilePage(api: api)),
          ),
          LinkTile(
            icon: Icons.favorite_border,
            title: 'My donations',
            onTap: () => showPage(context, DonationList(api: api)),
          ),
          LinkTile(
            icon: Icons.event_outlined,
            title: 'My activities',
            onTap: () => showPage(context, ActivitiesPage(api: api)),
          ),
          LinkTile(
            icon: Icons.description_outlined,
            title: 'Volunteer Applications',
            onTap: () => showPage(context, ApplicationsPage(api: api)),
          ),
          LinkTile(
            icon: Icons.forum_outlined,
            title: 'My questions',
            onTap: () => showPage(context, QuestionsPage(api: api)),
          ),
          LinkTile(
            icon: Icons.send_outlined,
            title: 'Invite a Friend',
            onTap: () => showPage(context, InvitationsPage(api: api)),
          ),
        ],
        const SizedBox(height: 10),
        LinkTile(
          icon: Icons.help_outline,
          title: 'Help Center',
          onTap: () => showPage(context, HelpPage(api: api)),
        ),
        if (api.signedIn)
          TextButton(onPressed: api.signOut, child: const Text('Sign out')),
      ],
    ),
  );
}

class AuthPage extends StatefulWidget {
  const AuthPage({super.key, required this.api, this.register = false});
  final GiveAidApi api;
  final bool register;
  @override
  State<AuthPage> createState() => _AuthPageState();
}

class _AuthPageState extends State<AuthPage> {
  final form = GlobalKey<FormState>();
  final name = TextEditingController();
  final phone = TextEditingController();
  final occupation = TextEditingController();
  final organization = TextEditingController();
  final email = TextEditingController();
  final password = TextEditingController();
  final confirmPassword = TextEditingController();
  late bool register = widget.register;
  bool busy = false;
  bool showPassword = false;
  bool showConfirmPassword = false;
  Object? error;

  Future<void> submit() async {
    if (busy || !form.currentState!.validate()) return;
    setState(() {
      busy = true;
      error = null;
    });
    try {
      await widget.api.authenticate({
        if (register) ...{
          'fullName': name.text.trim(),
          if (phone.text.trim().isNotEmpty) 'phone': phone.text.trim(),
          if (occupation.text.trim().isNotEmpty)
            'occupation': occupation.text.trim(),
          if (organization.text.trim().isNotEmpty)
            'organizationName': organization.text.trim(),
        },
        'email': email.text.trim(),
        'password': password.text,
      }, register: register);
      if (mounted) Navigator.pop(context, true);
    } catch (failure) {
      if (mounted) setState(() => error = failure);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    name.dispose();
    phone.dispose();
    occupation.dispose();
    organization.dispose();
    email.dispose();
    password.dispose();
    confirmPassword.dispose();
    super.dispose();
  }

  void _switchMode(bool nextRegister) {
    if (busy || register == nextRegister) return;
    setState(() {
      register = nextRegister;
      error = null;
    });
  }

  @override
  Widget build(BuildContext context) {
    final topPad = MediaQuery.paddingOf(context).top;
    final bottomPad = MediaQuery.paddingOf(context).bottom;
    return Scaffold(
      backgroundColor: navy,
      body: LayoutBuilder(
        builder: (context, constraints) => SingleChildScrollView(
          keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
          child: ConstrainedBox(
            constraints: BoxConstraints(minHeight: constraints.maxHeight),
            child: IntrinsicHeight(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  // Top deep-sage brand header
                  DecoratedBox(
                    decoration: const BoxDecoration(
                      gradient: LinearGradient(
                        begin: Alignment.topLeft,
                        end: Alignment.bottomRight,
                        colors: [Color(0xFF1F3E35), Color(0xFF356859)],
                      ),
                    ),
                    child: Padding(
                      padding: EdgeInsets.fromLTRB(20, topPad + 12, 20, 28),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            children: [
                              Material(
                                color: const Color(0x1FFAF7F0),
                                shape: const CircleBorder(),
                                clipBehavior: Clip.antiAlias,
                                child: IconButton(
                                  tooltip: 'Back',
                                  icon: const Icon(
                                    Icons.arrow_back_rounded,
                                    color: Color(0xFFFAF7F0),
                                    size: 21,
                                  ),
                                  onPressed: () => Navigator.of(context).maybePop(),
                                ),
                              ),
                              const SizedBox(width: 12),
                              DecoratedBox(
                                decoration: BoxDecoration(
                                  color: const Color(0x18FAF7F0),
                                  borderRadius: BorderRadius.circular(999),
                                  border: Border.all(
                                    color: const Color(0x2CFAF7F0),
                                  ),
                                ),
                                child: const Padding(
                                  padding: EdgeInsets.symmetric(
                                    horizontal: 11,
                                    vertical: 5,
                                  ),
                                  child: Row(
                                    mainAxisSize: MainAxisSize.min,
                                    children: [
                                      Icon(
                                        Icons.volunteer_activism_outlined,
                                        size: 14,
                                        color: peach,
                                      ),
                                      SizedBox(width: 6),
                                      Text(
                                        'GIVE-AID',
                                        style: TextStyle(
                                          color: Color(0xFFFAF7F0),
                                          fontSize: 11.5,
                                          fontWeight: FontWeight.w800,
                                          letterSpacing: 0.9,
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 24),
                          Text(
                            register ? 'Start your journey' : 'Welcome back',
                            style: Theme.of(context).textTheme.headlineLarge
                                ?.copyWith(
                                  color: const Color(0xFFFAF7F0),
                                  fontSize: 31,
                                ),
                          ),
                          const SizedBox(height: 6),
                          Text(
                            register
                                ? 'Join Give-AID to track donations and community activities.'
                                : 'Sign in to manage your donations and volunteer activities.',
                            style: const TextStyle(
                              color: Color(0xFFDCE8DD),
                              fontSize: 14.5,
                              height: 1.45,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),

                  // Full-height rounded bottom form sheet
                  Expanded(
                    child: DecoratedBox(
                      decoration: const BoxDecoration(
                        color: canvas,
                        borderRadius: BorderRadius.vertical(
                          top: Radius.circular(28),
                        ),
                      ),
                      child: Padding(
                        padding: EdgeInsets.fromLTRB(
                          22,
                          24,
                          22,
                          bottomPad + 20,
                        ),
                        child: Form(
                          key: form,
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              // Native segmented switcher
                              DecoratedBox(
                                decoration: BoxDecoration(
                                  color: const Color(0xFFECEFE9),
                                  borderRadius: BorderRadius.circular(14),
                                  border: Border.all(color: edge),
                                ),
                                child: Padding(
                                  padding: const EdgeInsets.all(4),
                                  child: Row(
                                    children: [
                                      Expanded(
                                        child: _AuthModeSegment(
                                          label: 'Sign in',
                                          active: !register,
                                          onTap: () => _switchMode(false),
                                        ),
                                      ),
                                      Expanded(
                                        child: _AuthModeSegment(
                                          label: 'Create account',
                                          active: register,
                                          onTap: () => _switchMode(true),
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                              const SizedBox(height: 22),
                              if (register) ...[
                                AppField(
                                  'Full name',
                                  name,
                                  max: 150,
                                  inputAction: TextInputAction.next,
                                  autofillHints: const [AutofillHints.name],
                                  prefixIcon: const Icon(
                                    Icons.person_outline_rounded,
                                    size: 20,
                                    color: muted,
                                  ),
                                ),
                                AppField(
                                  'Phone number (optional)',
                                  phone,
                                  max: 25,
                                  requiredField: false,
                                  type: TextInputType.phone,
                                  inputAction: TextInputAction.next,
                                  autofillHints: const [
                                    AutofillHints.telephoneNumber,
                                  ],
                                  prefixIcon: const Icon(
                                    Icons.phone_outlined,
                                    size: 20,
                                    color: muted,
                                  ),
                                  validate: (value) =>
                                      value.isNotEmpty &&
                                          !RegExp(
                                            r'^[0-9+(). \-]*$',
                                          ).hasMatch(value)
                                      ? 'Enter a valid phone number.'
                                      : null,
                                ),
                                AppField(
                                  'Occupation (optional)',
                                  occupation,
                                  max: 100,
                                  requiredField: false,
                                  inputAction: TextInputAction.next,
                                  autofillHints: const [
                                    AutofillHints.jobTitle,
                                  ],
                                  prefixIcon: const Icon(
                                    Icons.work_outline_rounded,
                                    size: 20,
                                    color: muted,
                                  ),
                                ),
                                AppField(
                                  'Organization (optional)',
                                  organization,
                                  max: 150,
                                  requiredField: false,
                                  inputAction: TextInputAction.next,
                                  autofillHints: const [
                                    AutofillHints.organizationName,
                                  ],
                                  prefixIcon: const Icon(
                                    Icons.business_outlined,
                                    size: 20,
                                    color: muted,
                                  ),
                                ),
                              ],
                              AppField(
                                'Email',
                                email,
                                max: 254,
                                type: TextInputType.emailAddress,
                                inputAction: TextInputAction.next,
                                autofillHints: const [AutofillHints.email],
                                prefixIcon: const Icon(
                                  Icons.mail_outline_rounded,
                                  size: 20,
                                  color: muted,
                                ),
                              ),
                              AppField(
                                'Password',
                                password,
                                max: 128,
                                secret: !showPassword,
                                inputAction: register
                                    ? TextInputAction.next
                                    : TextInputAction.done,
                                autofillHints: [
                                  register
                                      ? AutofillHints.newPassword
                                      : AutofillHints.password,
                                ],
                                prefixIcon: const Icon(
                                  Icons.lock_outline_rounded,
                                  size: 20,
                                  color: muted,
                                ),
                                suffixIcon: IconButton(
                                  tooltip: showPassword
                                      ? 'Hide password'
                                      : 'Show password',
                                  icon: Icon(
                                    showPassword
                                        ? Icons.visibility_off_outlined
                                        : Icons.visibility_outlined,
                                    size: 20,
                                    color: muted,
                                  ),
                                  onPressed: () => setState(
                                    () => showPassword = !showPassword,
                                  ),
                                ),
                                validate: (_) =>
                                    register && password.text.length < 12
                                    ? 'Use at least 12 characters.'
                                    : null,
                              ),
                              if (register) ...[
                                const Padding(
                                  padding: EdgeInsets.only(left: 4, bottom: 12),
                                  child: Text(
                                    'Use a password with 12 to 128 characters.',
                                    style: TextStyle(
                                      fontSize: 12.5,
                                      color: muted,
                                    ),
                                  ),
                                ),
                                AppField(
                                  'Confirm password',
                                  confirmPassword,
                                  max: 128,
                                  secret: !showConfirmPassword,
                                  inputAction: TextInputAction.done,
                                  autofillHints: const [
                                    AutofillHints.newPassword,
                                  ],
                                  prefixIcon: const Icon(
                                    Icons.lock_outline_rounded,
                                    size: 20,
                                    color: muted,
                                  ),
                                  suffixIcon: IconButton(
                                    tooltip: showConfirmPassword
                                        ? 'Hide confirm password'
                                        : 'Show confirm password',
                                    icon: Icon(
                                      showConfirmPassword
                                          ? Icons.visibility_off_outlined
                                          : Icons.visibility_outlined,
                                      size: 20,
                                      color: muted,
                                    ),
                                    onPressed: () => setState(
                                      () => showConfirmPassword =
                                          !showConfirmPassword,
                                    ),
                                  ),
                                  validate: (_) =>
                                      confirmPassword.text != password.text
                                      ? 'The passwords do not match.'
                                      : null,
                                ),
                              ],
                              if (error != null) ...[
                                const SizedBox(height: 4),
                                PageMessage('$error'),
                              ],
                              const SizedBox(height: 8),
                              FilledButton(
                                onPressed: busy ? null : submit,
                                style: FilledButton.styleFrom(
                                  minimumSize: const Size.fromHeight(52),
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(14),
                                  ),
                                ),
                                child: Text(
                                  busy
                                      ? 'Please wait…'
                                      : register
                                      ? 'Create account'
                                      : 'Sign in',
                                ),
                              ),
                              const Spacer(),
                              const SizedBox(height: 20),
                              const Divider(color: edge),
                              const SizedBox(height: 4),
                              Wrap(
                                alignment: WrapAlignment.center,
                                crossAxisAlignment: WrapCrossAlignment.center,
                                spacing: 2,
                                children: [
                                  Text(
                                    register
                                        ? 'Already have an account?'
                                        : 'New to Give-AID?',
                                    style: const TextStyle(
                                      fontSize: 13.5,
                                      color: muted,
                                    ),
                                  ),
                                  TextButton(
                                    onPressed: busy
                                        ? null
                                        : () => _switchMode(!register),
                                    child: Text(
                                      register
                                          ? 'Sign in'
                                          : 'Create an account',
                                    ),
                                  ),
                                ],
                              ),
                            ],
                          ),
                        ),
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _AuthModeSegment extends StatelessWidget {
  const _AuthModeSegment({
    required this.label,
    required this.active,
    required this.onTap,
  });

  final String label;
  final bool active;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => AnimatedContainer(
    duration: const Duration(milliseconds: 180),
    curve: Curves.easeOut,
    decoration: BoxDecoration(
      color: active ? Colors.white : Colors.transparent,
      borderRadius: BorderRadius.circular(10),
      boxShadow: active
          ? const [
              BoxShadow(
                color: Color(0x1424473D),
                blurRadius: 8,
                offset: Offset(0, 2),
              ),
            ]
          : null,
    ),
    child: Material(
      color: Colors.transparent,
      child: InkWell(
        borderRadius: BorderRadius.circular(10),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: 11),
          child: Text(
            label,
            textAlign: TextAlign.center,
            style: TextStyle(
              fontSize: 13.5,
              fontWeight: active ? FontWeight.w700 : FontWeight.w600,
              color: active ? navy : muted,
            ),
          ),
        ),
      ),
    ),
  );
}

class HelpPage extends StatelessWidget {
  const HelpPage({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Help Center',
    body: PageScroll(
      children: [
        LinkTile(
          icon: Icons.info_outline,
          title: 'Help articles',
          onTap: () => showPage(
            context,
            ContentPage(api: api, slug: 'help-centre', title: 'Help articles'),
          ),
        ),
        LinkTile(
          icon: Icons.mail_outline,
          title: 'Contact GIVE-AID',
          onTap: () => showPage(
            context,
            ContentPage(
              api: api,
              slug: 'contact-us',
              title: 'Contact GIVE-AID',
            ),
          ),
        ),
        LinkTile(
          icon: Icons.forum_outlined,
          title: 'Ask a question',
          onTap: () async {
            if (await requireMember(context, api) && context.mounted) {
              await showPage(context, QuestionsPage(api: api));
            }
          },
        ),
        LinkTile(
          icon: Icons.privacy_tip_outlined,
          title: 'Privacy policy',
          onTap: () => openExternal(context, api.website.resolve('/privacy')),
        ),
        LinkTile(
          icon: Icons.rule_outlined,
          title: 'Terms of use',
          onTap: () => openExternal(context, api.website.resolve('/terms')),
        ),
      ],
    ),
  );
}

class ContentPage extends StatelessWidget {
  const ContentPage({
    super.key,
    required this.api,
    required this.slug,
    required this.title,
  });
  final GiveAidApi api;
  final String slug, title;
  @override
  Widget build(BuildContext context) => AppPage(
    title: title,
    body: AsyncContent<Json>(
      load: () => api.get('/api/pages/$slug'),
      builder: (row) => PageScroll(
        children: [
          Text(
            row.str('title'),
            style: Theme.of(context).textTheme.headlineMedium,
          ),
          const SizedBox(height: 12),
          Article(base: api.base, plain: row.str('body')),
        ],
      ),
    ),
  );
}

class QuestionsPage extends StatefulWidget {
  const QuestionsPage({super.key, required this.api});
  final GiveAidApi api;
  @override
  State<QuestionsPage> createState() => _QuestionsPageState();
}

class _QuestionsPageState extends State<QuestionsPage> {
  int revision = 0;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'My Questions',
    actions: [
      IconButton(
        tooltip: 'Refresh conversations',
        icon: const Icon(Icons.refresh_rounded),
        onPressed: () => setState(() => revision++),
      ),
    ],
    body: MemberRecords(
      api: widget.api,
      endpoint: '/api/queries',
      statuses: questionStatuses,
      searchHint: 'Search your questions',
      revision: revision,
      header: Padding(
        padding: const EdgeInsets.only(bottom: 18),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const Text('Get help and keep your conversations in one place.'),
            const SizedBox(height: 12),
            FilledButton.icon(
              onPressed: () async {
                await showPage<void>(context, NewQuestion(api: widget.api));
                if (mounted) setState(() => revision++);
              },
              icon: const Icon(Icons.add_comment_outlined, size: 20),
              label: const Text('New Question'),
            ),
          ],
        ),
      ),
      empty: 'How can we help? Start a question and the Give-AID team will respond here.',
      row: (context, row) => SupportConversationTile(
        row: row,
        onTap: () async {
          await showPage(
            context,
            QuestionThread(api: widget.api, id: row.str('id')),
          );
          if (mounted) setState(() => revision++);
        },
      ),
    ),
  );
}

class NewQuestion extends StatefulWidget {
  const NewQuestion({super.key, required this.api});
  final GiveAidApi api;
  @override
  State<NewQuestion> createState() => _NewQuestionState();
}

class _NewQuestionState extends State<NewQuestion> {
  final form = GlobalKey<FormState>();
  final subject = TextEditingController();
  final body = TextEditingController();
  bool busy = false;
  Object? error;
  Future<void> send() async {
    if (busy) return;
    FocusScope.of(context).unfocus();
    final invalid = form.currentState!.validateGranularly();
    if (invalid.isNotEmpty) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        final target = invalid.first.context;
        if (target.mounted) Scrollable.ensureVisible(target, alignment: .15);
      });
      return;
    }
    setState(() {
      busy = true;
      error = null;
    });
    try {
      final created = await widget.api.request(
        '/api/queries',
        member: true,
        method: 'POST',
        body: {'subject': subject.text.trim(), 'content': body.text.trim()},
      );
      if (created is! Json || (int.tryParse(created.str('id')) ?? 0) <= 0) {
        throw const ApiFailure(
          'The conversation could not be opened. Refresh My Questions to check your submission.',
        );
      }
      if (mounted) {
        Navigator.pushReplacement(
          context,
          MaterialPageRoute<void>(
            builder: (_) =>
                QuestionThread(api: widget.api, id: created.str('id')),
          ),
        );
      }
    } catch (failure) {
      if (mounted) setState(() => error = failure);
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    subject.dispose();
    body.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => SupportCompose(
    formKey: form,
    subject: subject,
    message: body,
    busy: busy,
    error: error,
    onSend: send,
  );
}

class QuestionThread extends StatefulWidget {
  const QuestionThread({super.key, required this.api, required this.id});
  final GiveAidApi api;
  final String id;
  @override
  State<QuestionThread> createState() => _QuestionThreadState();
}

class _QuestionThreadState extends State<QuestionThread> {
  final reply = TextEditingController();

  @override
  void didUpdateWidget(covariant QuestionThread oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.id != widget.id) reply.clear();
  }

  @override
  void dispose() {
    reply.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => SupportConversation(
    key: ValueKey(widget.id),
    api: widget.api,
    id: widget.id,
    draft: reply,
    onNewQuestion: () => showPage<void>(context, NewQuestion(api: widget.api)),
  );
}
