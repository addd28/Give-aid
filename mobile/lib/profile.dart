import 'package:flutter/material.dart';

import 'api.dart';
import 'ui.dart';

String profileInitials(String name) {
  final words = name
      .trim()
      .split(RegExp(r'\s+'))
      .where((word) => word.isNotEmpty)
      .toList();
  if (words.isEmpty) return '?';
  return (words.first.characters.first +
          (words.length > 1 ? words.last.characters.first : ''))
      .toUpperCase();
}

class ProfileIdentity extends StatelessWidget {
  const ProfileIdentity({super.key, required this.user});
  final Json user;

  @override
  Widget build(BuildContext context) {
    final fullName = user.str('fullName', 'Your profile');
    final email = user.str('email');
    final created = user.str('createdAtUtc');
    final isAdmin = user.str('role') == 'Admin';
    final hasActive = user['isActive'] is bool;
    final isActive = user.flag('isActive');

    return Container(
      margin: const EdgeInsets.only(bottom: 16),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(22),
        gradient: const LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [Color(0xFF1F3E35), Color(0xFF336052)],
        ),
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
            top: -32,
            child: IgnorePointer(
              child: Container(
                width: 132,
                height: 132,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  color: Colors.white.withValues(alpha: 0.06),
                ),
              ),
            ),
          ),
          Positioned(
            left: -20,
            bottom: -36,
            child: IgnorePointer(
              child: Container(
                width: 96,
                height: 96,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  color: peach.withValues(alpha: 0.1),
                ),
              ),
            ),
          ),
          Padding(
            padding: const EdgeInsets.all(18),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  crossAxisAlignment: CrossAxisAlignment.center,
                  children: [
                    Semantics(
                      label: 'Profile initials: ${profileInitials(fullName)}',
                      child: Container(
                        padding: const EdgeInsets.all(3),
                        decoration: BoxDecoration(
                          shape: BoxShape.circle,
                          border: Border.all(
                            color: Colors.white.withValues(alpha: 0.35),
                            width: 1.5,
                          ),
                        ),
                        child: CircleAvatar(
                          radius: 28,
                          backgroundColor: const Color(0xFFFAF7F0),
                          foregroundColor: teal,
                          child: Text(
                            profileInitials(fullName),
                            style: const TextStyle(
                              fontSize: 22,
                              fontWeight: FontWeight.w800,
                              letterSpacing: -0.3,
                            ),
                          ),
                        ),
                      ),
                    ),
                    const SizedBox(width: 14),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            fullName,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.titleLarge
                                ?.copyWith(
                                  color: Colors.white,
                                  fontWeight: FontWeight.w800,
                                  height: 1.2,
                                ),
                          ),
                          if (email.isNotEmpty) ...[
                            const SizedBox(height: 4),
                            Text(
                              email,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: Theme.of(context).textTheme.bodyMedium
                                  ?.copyWith(color: const Color(0xFFD6E6DD)),
                            ),
                          ],
                          if (created.isNotEmpty) ...[
                            const SizedBox(height: 5),
                            Row(
                              children: [
                                const Icon(
                                  Icons.calendar_today_outlined,
                                  size: 12.5,
                                  color: Color(0xFFB3CEC0),
                                ),
                                const SizedBox(width: 5),
                                Expanded(
                                  child: Text(
                                    'Member since ${dateLabel(created)}',
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: Theme.of(context).textTheme.bodySmall
                                        ?.copyWith(
                                          color: const Color(0xFFC5DDD0),
                                          fontSize: 12,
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
                ),
                const SizedBox(height: 15),
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  children: [
                    _IdentityPill(
                      icon: isAdmin
                          ? Icons.shield_outlined
                          : Icons.person_outline_rounded,
                      label: isAdmin ? 'Administrator' : 'Member',
                    ),
                    if (hasActive)
                      _IdentityPill(
                        dotColor: isActive
                            ? const Color(0xFF8BE2B0)
                            : peach,
                        label: isActive ? 'Active' : 'Deactivated',
                      ),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _IdentityPill extends StatelessWidget {
  const _IdentityPill({this.icon, this.dotColor, required this.label});

  final IconData? icon;
  final Color? dotColor;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      decoration: BoxDecoration(
        color: Colors.white.withValues(alpha: 0.14),
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: Colors.white.withValues(alpha: 0.2)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (icon != null) ...[
            Icon(icon, size: 13.5, color: const Color(0xFFE7F2EC)),
            const SizedBox(width: 5),
          ] else if (dotColor != null) ...[
            Container(
              width: 7,
              height: 7,
              decoration: BoxDecoration(
                color: dotColor,
                shape: BoxShape.circle,
              ),
            ),
            const SizedBox(width: 6),
          ],
          Text(
            label,
            style: const TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.w700,
              color: Colors.white,
            ),
          ),
        ],
      ),
    );
  }
}

class ProfilePage extends StatefulWidget {
  const ProfilePage({super.key, required this.api});
  final GiveAidApi api;
  @override
  State<ProfilePage> createState() => _ProfilePageState();
}

class _ProfilePageState extends State<ProfilePage> {
  final form = GlobalKey<FormState>();
  final requestError = GlobalKey();
  final name = TextEditingController();
  final phone = TextEditingController();
  final occupation = TextEditingController();
  final organization = TextEditingController();
  Json profile = {};
  bool loading = true;
  bool busy = false;
  bool saved = false;
  bool applying = false;
  bool allowExit = false;
  bool conflict = false;
  Object? error;

  Json get fields => {
    'fullName': name.text.trim(),
    'phone': phone.text.trim(),
    'occupation': occupation.text.trim(),
    'organizationName': organization.text.trim(),
  };
  bool get dirty => fields.entries.any(
    (field) => field.value != profile.str(field.key).trim(),
  );

  @override
  void initState() {
    super.initState();
    for (final controller in [name, phone, occupation, organization]) {
      controller.addListener(changed);
    }
    load();
  }

  void changed() {
    if (mounted && !applying) setState(() => saved = false);
  }

  void applyProfile(Json user) {
    applying = true;
    profile = Map.of(user);
    name.text = user.str('fullName');
    phone.text = user.str('phone');
    occupation.text = user.str('occupation');
    organization.text = user.str('organizationName');
    applying = false;
  }

  Future<void> load() async {
    setState(() {
      loading = true;
      error = null;
      saved = false;
      conflict = false;
    });
    try {
      // Load the current version from the server, not the sign-in snapshot.
      final current = await widget.api.refreshProfile();
      if (mounted) setState(() => applyProfile(current));
    } catch (failure) {
      if (mounted) setState(() => error = failure);
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  Future<bool> confirmDiscard({bool reload = false}) async =>
      await showDialog<bool>(
        context: context,
        builder: (context) => AlertDialog(
          title: Text(reload ? 'Reload profile?' : 'Discard changes?'),
          content: Text(
            reload
                ? 'Your unsaved changes will be replaced with the latest profile.'
                : 'Your changes have not been saved.',
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(context, false),
              child: const Text('Keep editing'),
            ),
            FilledButton(
              onPressed: () => Navigator.pop(context, true),
              child: Text(reload ? 'Reload' : 'Discard'),
            ),
          ],
        ),
      ) ??
      false;

  Future<void> reload() async {
    if (busy || loading) return;
    if (dirty && !await confirmDiscard(reload: true)) return;
    if (mounted) await load();
  }

  Future<void> save() async {
    if (busy || loading || !dirty) return;
    FocusScope.of(context).unfocus();
    final invalid = form.currentState!.validateGranularly();
    if (invalid.isNotEmpty) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        final target = invalid.first.context;
        if (target.mounted) {
          Scrollable.ensureVisible(
            target,
            alignment: .15,
            duration: const Duration(milliseconds: 200),
          );
        }
      });
      return;
    }
    setState(() {
      busy = true;
      error = null;
      saved = false;
      conflict = false;
    });
    try {
      await widget.api.updateProfile({
        ...fields,
        'rowVersion': profile.str('rowVersion'),
      });
      if (!widget.api.signedIn) {
        throw const ApiFailure('Please sign in again to update your profile.');
      }
      if (mounted) {
        setState(() {
          applyProfile(widget.api.user);
          saved = true;
        });
      }
    } catch (failure) {
      if (mounted) {
        setState(() {
          error = failure;
          conflict = failure is ApiFailure && failure.status == 409;
        });
        WidgetsBinding.instance.addPostFrameCallback((_) {
          final target = requestError.currentContext;
          if (target != null && target.mounted) {
            Scrollable.ensureVisible(
              target,
              alignment: .3,
              duration: const Duration(milliseconds: 200),
            );
          }
        });
      }
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    for (final controller in [name, phone, occupation, organization]) {
      controller.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => PopScope(
    canPop: allowExit || (!dirty && !busy),
    onPopInvokedWithResult: (didPop, result) async {
      if (didPop || busy || !await confirmDiscard() || !mounted) return;
      setState(() => allowExit = true);
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) Navigator.pop(context);
      });
    },
    child: AppPage(
      title: 'My Profile',
      actions: [
        IconButton(
          tooltip: 'Reload Profile',
          onPressed: busy || loading ? null : reload,
          icon: const Icon(Icons.refresh_rounded),
        ),
      ],
      body: loading
          ? const Center(
              child: CircularProgressIndicator(
                semanticsLabel: 'Loading your profile',
              ),
            )
          : profile.isEmpty
          ? PageScroll(children: [PageMessage('$error', retry: load)])
          : Form(
              key: form,
              child: PageScroll(
                footer: ActionFooter(
                  caption: Semantics(
                    liveRegion: true,
                    child: Text(
                      saved
                          ? 'Profile saved.'
                          : busy
                          ? 'Saving your changes…'
                          : dirty
                          ? 'You have unsaved changes.'
                          : 'Your profile is up to date.',
                      textAlign: TextAlign.center,
                      style: TextStyle(
                        fontSize: 12.5,
                        fontWeight: saved || dirty
                            ? FontWeight.w600
                            : FontWeight.w500,
                        color: saved
                            ? teal
                            : dirty
                            ? terracotta
                            : muted,
                      ),
                    ),
                  ),
                  button: FilledButton.icon(
                    onPressed: busy || !dirty ? null : save,
                    icon: busy
                        ? const SizedBox.square(
                            dimension: 18,
                            child: CircularProgressIndicator(strokeWidth: 2),
                          )
                        : const Icon(Icons.check_rounded, size: 20),
                    label: Text(busy ? 'Saving…' : 'Save Changes'),
                  ),
                ),
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      ProfileIdentity(user: profile),
                      _ProfileSection(
                        title: 'Personal Information',
                        icon: Icons.person_outline_rounded,
                        subtitle:
                            'Your full name is required. Contact details help organizers reach you.',
                        children: [
                          AppField(
                            'Full Name',
                            name,
                            key: const ValueKey('profile-name'),
                            requiredField: false,
                            readOnly: busy,
                            prefixIcon: const Icon(
                              Icons.badge_outlined,
                              size: 20,
                              color: muted,
                            ),
                            inputAction: TextInputAction.next,
                            autofillHints: const [AutofillHints.name],
                            validate: (value) => value.isEmpty
                                ? 'Please enter your full name.'
                                : null,
                          ),
                          AppField(
                            'Phone Number (optional)',
                            phone,
                            key: const ValueKey('profile-phone'),
                            max: 25,
                            requiredField: false,
                            readOnly: busy,
                            prefixIcon: const Icon(
                              Icons.phone_outlined,
                              size: 20,
                              color: muted,
                            ),
                            type: TextInputType.phone,
                            inputAction: TextInputAction.next,
                            autofillHints: const [
                              AutofillHints.telephoneNumber,
                            ],
                            validate: (value) =>
                                value.isEmpty ||
                                    RegExp(r'^[0-9+(). \-]+$').hasMatch(value)
                                ? null
                                : 'Enter a valid phone number.',
                          ),
                        ],
                      ),
                      _ProfileSection(
                        title: 'Work & Organization',
                        icon: Icons.work_outline_rounded,
                        subtitle:
                            'Optional information about your work and organization.',
                        children: [
                          AppField(
                            'Occupation (optional)',
                            occupation,
                            key: const ValueKey('profile-occupation'),
                            max: 100,
                            requiredField: false,
                            readOnly: busy,
                            prefixIcon: const Icon(
                              Icons.work_outline_rounded,
                              size: 20,
                              color: muted,
                            ),
                            inputAction: TextInputAction.next,
                            autofillHints: const [AutofillHints.jobTitle],
                          ),
                          AppField(
                            'Organization (optional)',
                            organization,
                            key: const ValueKey('profile-organization'),
                            max: 150,
                            requiredField: false,
                            readOnly: busy,
                            prefixIcon: const Icon(
                              Icons.apartment_rounded,
                              size: 20,
                              color: muted,
                            ),
                            inputAction: TextInputAction.done,
                            autofillHints: const [
                              AutofillHints.organizationName,
                            ],
                          ),
                        ],
                      ),
                      if (error != null)
                        Semantics(
                          key: requestError,
                          liveRegion: true,
                          child: Container(
                            margin: const EdgeInsets.only(bottom: 14),
                            padding: const EdgeInsets.all(14),
                            decoration: BoxDecoration(
                              color: const Color(0xFFFFF5F2),
                              borderRadius: BorderRadius.circular(16),
                              border: Border.all(
                                color: terracotta.withValues(alpha: 0.35),
                              ),
                            ),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Row(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    const Icon(
                                      Icons.error_outline_rounded,
                                      size: 18,
                                      color: terracotta,
                                    ),
                                    const SizedBox(width: 9),
                                    Expanded(
                                      child: Text(
                                        conflict
                                            ? 'Your profile changed on another device. Reload to review the latest details before saving.'
                                            : '$error',
                                        style: const TextStyle(
                                          fontSize: 13.5,
                                          color: navy,
                                          height: 1.4,
                                        ),
                                      ),
                                    ),
                                  ],
                                ),
                                if (conflict) ...[
                                  const SizedBox(height: 6),
                                  TextButton.icon(
                                    onPressed: busy ? null : reload,
                                    icon: const Icon(Icons.refresh),
                                    label: const Text('Reload Profile'),
                                  ),
                                ],
                              ],
                            ),
                          ),
                        ),
                    ],
                  ),
                ],
              ),
            ),
    ),
  );
}

class _ProfileSection extends StatelessWidget {
  const _ProfileSection({
    required this.title,
    required this.subtitle,
    required this.icon,
    required this.children,
  });
  final String title;
  final String subtitle;
  final IconData icon;
  final List<Widget> children;
  @override
  Widget build(BuildContext context) => Container(
    margin: const EdgeInsets.only(bottom: 14),
    padding: const EdgeInsets.fromLTRB(16, 16, 16, 6),
    decoration: BoxDecoration(
      color: Colors.white,
      borderRadius: BorderRadius.circular(20),
      border: Border.all(color: edge),
    ),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              width: 36,
              height: 36,
              decoration: BoxDecoration(
                color: mint,
                borderRadius: BorderRadius.circular(11),
              ),
              child: Icon(icon, color: teal, size: 19),
            ),
            const SizedBox(width: 11),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    title,
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      color: navy,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    subtitle,
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: muted,
                      height: 1.35,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
        const SizedBox(height: 16),
        ...children,
      ],
    ),
  );
}
