import 'dart:math';

import 'package:flutter/material.dart';

import 'api.dart';
import 'discover.dart';
import 'member_records.dart';
import 'ui.dart';

class DonationStart extends StatelessWidget {
  const DonationStart({super.key, required this.api, this.programme});
  final GiveAidApi api;
  final Json? programme;
  @override
  Widget build(BuildContext context) => AppPage(
    title: programme == null ? 'Donate to Give-AID' : 'Donate to This Campaign',
    body: AsyncContent<Json>(
      load: () => api.get(
        '/api/checkout',
        query: {if (programme != null) 'programmeId': programme!.str('id')},
      ),
      builder: (checkout) =>
          _DonationForm(api: api, programme: programme, checkout: checkout),
    ),
  );
}

class _DonationForm extends StatefulWidget {
  const _DonationForm({
    required this.api,
    required this.programme,
    required this.checkout,
  });
  final GiveAidApi api;
  final Json? programme;
  final Json checkout;
  @override
  State<_DonationForm> createState() => _DonationFormState();
}

class _DonationFormState extends State<_DonationForm> {
  static const amounts = [10, 25, 50, 100];
  final form = GlobalKey<FormState>();
  final requestError = GlobalKey();
  final amount = TextEditingController(text: '10.00');
  late final name = TextEditingController(
    text: widget.api.user.str('fullName'),
  );
  late final email = TextEditingController(text: widget.api.user.str('email'));
  final message = TextEditingController();
  late final intent = List.generate(
    16,
    (_) => Random.secure().nextInt(256).toRadixString(16).padLeft(2, '0'),
  ).join();
  late final member = widget.api.signedIn;
  Json? payload;
  String? checkoutToken;
  bool anonymous = false;
  bool busy = false;
  Object? error;

  String usdAmount(String value) => donationAmount(value) ?? '';

  bool validAmount(String value) => donationAmount(value) != null;

  void reveal(BuildContext? Function() findTarget) {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final target = findTarget();
      if (target != null && target.mounted) {
        Scrollable.ensureVisible(
          target,
          alignment: .15,
          duration: const Duration(milliseconds: 220),
        );
      }
    });
  }

  Future<void> create() async {
    if (busy) return;
    FocusScope.of(context).unfocus();
    if (payload == null) {
      final invalid = form.currentState!.validateGranularly();
      if (invalid.isNotEmpty) {
        final target = invalid.first.context;
        reveal(() => target);
        return;
      }
    }
    setState(() {
      busy = true;
      error = null;
    });
    payload ??= {
      'programmeId': widget.programme?['id'],
      'generalCauseId': null,
      'isGiveAidSupport': widget.programme == null,
      if (widget.checkout.flag('isCampaignSandboxTest'))
        'isCampaignSandboxTest': true,
      'currency': 'USD',
      'amount': usdAmount(amount.text),
      'idempotencyKey': intent,
      'donorName': name.text.trim(),
      'donorEmail': email.text.trim(),
      'message': message.text.trim(),
      'isAnonymous': anonymous,
    };
    try {
      final api = widget.api;
      if (!member && checkoutToken == null) {
        final result = (await api.request(
          '/api/guest-donations/checkout',
          method: 'POST',
          body: {},
        )) as Json;
        checkoutToken = result.str('checkoutToken');
      }
      final row = (await api.request(
        member ? '/api/donations' : '/api/guest-donations',
        method: 'POST',
        body: payload!,
        member: member,
        extra: {if (!member) 'X-Guest-Checkout': checkoutToken!},
      )) as Json;
      final id = row.str('id');
      final access = row.str('guestAccessToken');
      if (!member && access.isNotEmpty) await api.rememberGuest(id, access);
      var openedPayPal = false;
      try {
        final order = await api.request(
          '/api/paypal/donations/$id/mobile-order',
          method: 'POST',
          body: {},
          member: member,
          guest: member ? null : access,
        );
        if (mounted && order is Json) {
          final approval = _validPayPalApprovalUri(order.str('approvalUrl'));
          if (approval != null) {
            openedPayPal = true;
            await openExternal(context, approval);
          }
        }
      } catch (_) {
        // Fall back to DonationDetail so the user can open PayPal manually.
      }
      if (!mounted) return;
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(
          builder: (_) => DonationDetail(
            api: api,
            id: id,
            guest: member ? null : access,
            openedPayPal: openedPayPal,
          ),
        ),
      );
    } catch (failure) {
      if (failure is ApiFailure && [400, 422].contains(failure.status)) {
        payload = null;
      }
      if (mounted) {
        setState(() => error = failure);
        reveal(() => requestError.currentContext);
      }
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  void dispose() {
    for (final field in [amount, name, email, message]) {
      field.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final info = widget.checkout;
    final canPay = info.flag('canPay');
    final testPayment = info.flag('isCampaignSandboxTest');
    final locked = busy || payload != null;
    return Form(
      key: form,
      child: PageScroll(
        footer: canPay
            ? ValueListenableBuilder<TextEditingValue>(
                valueListenable: amount,
                builder: (context, value, _) {
                  final total = usdAmount(value.text);
                  return ActionFooter(
                    caption: validAmount(total)
                        ? Text(
                            'Total · ${money(total)} USD',
                            textAlign: TextAlign.center,
                            style: Theme.of(context).textTheme.titleMedium,
                          )
                        : null,
                    button: FilledButton.icon(
                      onPressed: busy ? null : create,
                      iconAlignment: IconAlignment.end,
                      icon: busy
                          ? const SizedBox.square(
                              dimension: 15,
                              child: CircularProgressIndicator(strokeWidth: 2),
                            )
                          : const Icon(Icons.arrow_forward_rounded, size: 19),
                      label: Text(
                        busy
                            ? 'Saving…'
                            : payload != null
                            ? 'Retry donation request'
                            : 'Continue to payment',
                      ),
                    ),
                  );
                },
              )
            : null,
        children: [
          // Keep every input mounted so a pinned submit button validates offscreen fields too.
          Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Container(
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
                      top: -28,
                      child: IgnorePointer(
                        child: Container(
                          width: 124,
                          height: 124,
                          decoration: BoxDecoration(
                            shape: BoxShape.circle,
                            color: Colors.white.withValues(alpha: 0.06),
                          ),
                        ),
                      ),
                    ),
                    Padding(
                      padding: const EdgeInsets.all(18),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Wrap(
                            spacing: 8,
                            runSpacing: 6,
                            crossAxisAlignment: WrapCrossAlignment.center,
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 10,
                                  vertical: 5,
                                ),
                                decoration: BoxDecoration(
                                  color: Colors.white.withValues(alpha: 0.14),
                                  borderRadius: BorderRadius.circular(999),
                                  border: Border.all(
                                    color: Colors.white.withValues(alpha: 0.2),
                                  ),
                                ),
                                child: const Row(
                                  mainAxisSize: MainAxisSize.min,
                                  children: [
                                    Icon(
                                      Icons.verified_user_outlined,
                                      size: 13.5,
                                      color: peach,
                                    ),
                                    SizedBox(width: 6),
                                    Flexible(
                                      child: Text(
                                        'PayPal Sandbox',
                                        maxLines: 1,
                                        overflow: TextOverflow.ellipsis,
                                        style: TextStyle(
                                          fontSize: 11.5,
                                          fontWeight: FontWeight.w700,
                                          color: Colors.white,
                                        ),
                                      ),
                                    ),
                                  ],
                                ),
                              ),
                              Container(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 9,
                                  vertical: 4,
                                ),
                                decoration: BoxDecoration(
                                  color: peach.withValues(alpha: 0.2),
                                  borderRadius: BorderRadius.circular(999),
                                ),
                                child: const Text(
                                  'USD',
                                  style: TextStyle(
                                    fontSize: 11,
                                    fontWeight: FontWeight.w800,
                                    color: peach,
                                  ),
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 12),
                          Semantics(
                            header: true,
                            child: Text(
                              info.str('targetName'),
                              style: Theme.of(context).textTheme.titleLarge
                                  ?.copyWith(
                                    color: Colors.white,
                                    fontWeight: FontWeight.w800,
                                    height: 1.2,
                                  ),
                            ),
                          ),
                          if (info.str('recipientName').isNotEmpty) ...[
                            const SizedBox(height: 8),
                            Row(
                              children: [
                                const Icon(
                                  Icons.account_balance_outlined,
                                  size: 14,
                                  color: Color(0xFFB3CEC0),
                                ),
                                const SizedBox(width: 6),
                                Expanded(
                                  child: Text(
                                    'Recipient: ${info.str('recipientName')}',
                                    style: const TextStyle(
                                      fontSize: 13,
                                      fontWeight: FontWeight.w600,
                                      color: Color(0xFFE5F0EA),
                                    ),
                                  ),
                                ),
                              ],
                            ),
                          ],
                          if (info.flag('collectOnBehalf')) ...[
                            const SizedBox(height: 4),
                            Text(
                              'GIVE-AID collects on behalf of ${info.str('organizationName')}.',
                              style: const TextStyle(
                                fontSize: 12.5,
                                color: Color(0xFFC5DDD0),
                                height: 1.4,
                              ),
                            ),
                          ],
                          if (info.str('purpose').isNotEmpty) ...[
                            const SizedBox(height: 8),
                            Text(
                              info.str('purpose'),
                              style: const TextStyle(
                                fontSize: 13,
                                color: Color(0xFFD6E6DD),
                                height: 1.45,
                              ),
                            ),
                          ],
                          if (testPayment) ...[
                            const SizedBox(height: 10),
                            Container(
                              padding: const EdgeInsets.all(10),
                              decoration: BoxDecoration(
                                color: peach.withValues(alpha: 0.16),
                                borderRadius: BorderRadius.circular(12),
                                border: Border.all(
                                  color: peach.withValues(alpha: 0.35),
                                ),
                              ),
                              child: const Text(
                                'This payment uses USD test funds. Campaign fundraising totals are reported separately.',
                                style: TextStyle(
                                  fontSize: 12.5,
                                  color: Colors.white,
                                  height: 1.4,
                                ),
                              ),
                            ),
                          ],
                        ],
                      ),
                    ),
                  ],
                ),
              ),
              if (!canPay)
                PageMessage(
                  info.str('issue', 'This donation is currently unavailable.'),
                ),
              if (canPay) ...[
                Container(
                  margin: const EdgeInsets.only(bottom: 14),
                  padding: const EdgeInsets.fromLTRB(16, 16, 16, 6),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(20),
                    border: Border.all(color: edge),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Row(
                        children: [
                          Container(
                            width: 34,
                            height: 34,
                            decoration: BoxDecoration(
                              color: const Color(0xFFFCE9DF),
                              borderRadius: BorderRadius.circular(10),
                            ),
                            child: const Icon(
                              Icons.volunteer_activism_rounded,
                              size: 18,
                              color: terracotta,
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: Text(
                              'Choose an amount',
                              style: Theme.of(context).textTheme.titleMedium
                                  ?.copyWith(
                                    color: navy,
                                    fontWeight: FontWeight.w700,
                                  ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 14),
                      ValueListenableBuilder<TextEditingValue>(
                        valueListenable: amount,
                        builder: (context, current, _) {
                          final selectedCents = amountCents(
                            usdAmount(current.text),
                          );
                          return LayoutBuilder(
                            builder: (context, constraints) {
                              final tileW = (constraints.maxWidth - 10) / 2;
                              return Wrap(
                                spacing: 10,
                                runSpacing: 10,
                                children: [
                                  for (final value in amounts)
                                    SizedBox(
                                      width: tileW,
                                      child: ChoiceChip(
                                        selected:
                                            selectedCents ==
                                            BigInt.from(value * 100),
                                        showCheckmark: true,
                                        checkmarkColor: Colors.white,
                                        selectedColor: teal,
                                        backgroundColor: const Color(0xFFFAF7F0),
                                        side: BorderSide(
                                          color:
                                              selectedCents ==
                                                  BigInt.from(value * 100)
                                              ? teal
                                              : edge,
                                        ),
                                        shape: RoundedRectangleBorder(
                                          borderRadius: BorderRadius.circular(
                                            14,
                                          ),
                                        ),
                                        padding: const EdgeInsets.symmetric(
                                          horizontal: 8,
                                          vertical: 11,
                                        ),
                                        label: SizedBox(
                                          width: double.infinity,
                                          child: Text(
                                            money('$value'),
                                            textAlign: TextAlign.center,
                                            maxLines: 1,
                                            overflow: TextOverflow.ellipsis,
                                            style: TextStyle(
                                              fontSize: 14.5,
                                              fontWeight: FontWeight.w800,
                                              color:
                                                  selectedCents ==
                                                      BigInt.from(value * 100)
                                                  ? Colors.white
                                                  : navy,
                                            ),
                                          ),
                                        ),
                                        onSelected: locked
                                            ? null
                                            : (_) {
                                                FocusScope.of(
                                                  context,
                                                ).unfocus();
                                                amount.text = '$value.00';
                                              },
                                      ),
                                    ),
                                ],
                              );
                            },
                          );
                        },
                      ),
                      const SizedBox(height: 14),
                      AppField(
                        'Donation Amount',
                        amount,
                        prefixIcon: const Icon(
                          Icons.attach_money_rounded,
                          size: 20,
                          color: teal,
                        ),
                        suffixText: 'USD',
                        max: 19,
                        readOnly: locked,
                        inputAction: TextInputAction.next,
                        type: const TextInputType.numberWithOptions(
                          decimal: true,
                        ),
                        validate: (value) => validAmount(usdAmount(value))
                            ? null
                            : 'Enter a positive amount with up to 2 decimals.',
                      ),
                    ],
                  ),
                ),
                Container(
                  margin: const EdgeInsets.only(bottom: 14),
                  padding: const EdgeInsets.fromLTRB(16, 16, 16, 12),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(20),
                    border: Border.all(color: edge),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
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
                            child: const Icon(
                              Icons.person_outline_rounded,
                              size: 18,
                              color: teal,
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(
                                  'Donor details',
                                  style: Theme.of(context).textTheme.titleMedium
                                      ?.copyWith(
                                        color: navy,
                                        fontWeight: FontWeight.w700,
                                      ),
                                ),
                                const Text(
                                  'Used for your donation receipt & updates',
                                  style: TextStyle(fontSize: 12, color: muted),
                                ),
                              ],
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 16),
                      AutofillGroup(
                        onDisposeAction: AutofillContextAction.cancel,
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            AppField(
                              'Donor name',
                              name,
                              readOnly: locked,
                              prefixIcon: const Icon(
                                Icons.badge_outlined,
                                size: 20,
                                color: muted,
                              ),
                              inputAction: TextInputAction.next,
                              autofillHints: const [AutofillHints.name],
                            ),
                            AppField(
                              'Contact email',
                              email,
                              max: 254,
                              readOnly: locked,
                              prefixIcon: const Icon(
                                Icons.mail_outline_rounded,
                                size: 20,
                                color: muted,
                              ),
                              inputAction: TextInputAction.next,
                              type: TextInputType.emailAddress,
                              autofillHints: const [AutofillHints.email],
                            ),
                          ],
                        ),
                      ),
                      AppField(
                        'Message (optional)',
                        message,
                        max: 500,
                        lines: 2,
                        readOnly: locked,
                        requiredField: false,
                        prefixIcon: const Icon(
                          Icons.chat_bubble_outline_rounded,
                          size: 19,
                          color: muted,
                        ),
                      ),
                      if (!testPayment)
                        Padding(
                          padding: const EdgeInsets.only(top: 4),
                          child: Material(
                            color: const Color(0xFFFAF7F0),
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(14),
                              side: const BorderSide(color: edge),
                            ),
                            clipBehavior: Clip.antiAlias,
                            child: CheckboxListTile(
                              contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10,
                                vertical: 2,
                              ),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(14),
                              ),
                              controlAffinity: ListTileControlAffinity.leading,
                              activeColor: teal,
                              value: anonymous,
                              onChanged: locked
                                  ? null
                                  : (value) => setState(
                                      () => anonymous = value ?? false,
                                    ),
                              title: const Text(
                                'Hide my name in public donation history',
                                style: TextStyle(
                                  fontSize: 13.5,
                                  fontWeight: FontWeight.w500,
                                  color: navy,
                                ),
                              ),
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
                if (error != null)
                  Padding(
                    key: requestError,
                    padding: const EdgeInsets.only(top: 4, bottom: 8),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        PageMessage('$error'),
                        if (payload != null)
                          const Text(
                            'Retrying uses the same donation details and request ID.',
                          ),
                      ],
                    ),
                  ),
              ],
            ],
          ),
        ],
      ),
    );
  }
}

class DonationList extends StatelessWidget {
  const DonationList({super.key, required this.api});
  final GiveAidApi api;
  @override
  Widget build(BuildContext context) => AppPage(
    title: 'My Donations',
    body: MemberRecords(
      api: api,
      endpoint: '/api/donations',
      statuses: const {
        'Pending': 'Awaiting Payment',
        'Paid': 'Paid',
        'Cancelled': 'Canceled',
        'Expired': 'Expired',
      },
      searchHint: 'Search your donations',
      empty: 'Your account does not have any donations yet.',
      row: (context, row) => LinkTile(
        icon: Icons.favorite_border,
        title: row.str('targetName'),
        subtitle:
            '${money(row.str('amount'), row.str('currency'))} · ${row.str('status')}',
        onTap: () =>
            showPage(context, DonationDetail(api: api, id: row.str('id'))),
      ),
    ),
  );
}

class GuestLookup extends StatefulWidget {
  const GuestLookup({super.key, required this.api});
  final GiveAidApi api;
  @override
  State<GuestLookup> createState() => _GuestLookupState();
}

class _GuestLookupState extends State<GuestLookup> {
  final link = TextEditingController();
  late final recent = widget.api.latestGuestId();
  Future<void> openRecent(String id) async {
    final token = await widget.api.guestToken(id);
    if (!mounted) return;
    if (token == null || token.isEmpty) {
      notice(context, 'Paste the private link to open this donation.');
      return;
    }
    await showPage(
      context,
      DonationDetail(api: widget.api, id: id, guest: token),
    );
  }

  void open() {
    final uri = Uri.tryParse(link.text.trim());
    final id = uri?.pathSegments.lastOrNull;
    final token = uri != null && uri.fragment.startsWith('access=')
        ? uri.fragment.substring(7)
        : '';
    final validId = id != null && RegExp(r'^[1-9]\d{0,18}$').hasMatch(id);
    if (uri == null ||
        uri.originOrNull != widget.api.website.origin ||
        uri.pathSegments.length != 2 ||
        uri.pathSegments.first != 'donations' ||
        !validId ||
        !RegExp(r'^[a-zA-Z0-9_-]{20,256}$').hasMatch(token)) {
      notice(context, 'Paste a private donation link from GIVE-AID.');
      return;
    }
    showPage(context, DonationDetail(api: widget.api, id: id, guest: token));
  }

  @override
  void dispose() {
    link.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Private donation',
    body: PageScroll(
      children: [
        const Text(
          'Open the private link you saved after donating as a guest.',
        ),
        const SizedBox(height: 12),
        AppField(
          'Private donation link',
          link,
          max: 600,
          type: TextInputType.url,
        ),
        FilledButton(onPressed: open, child: const Text('Open donation')),
        FutureBuilder(
          future: recent,
          builder: (context, snapshot) => snapshot.data == null
              ? const SizedBox.shrink()
              : TextButton(
                  onPressed: () => openRecent(snapshot.data!),
                  child: const Text(
                    'Open latest guest donation on this device',
                  ),
                ),
        ),
      ],
    ),
  );
}

extension on Uri {
  String? get originOrNull =>
      hasAuthority &&
          (scheme == 'https' || scheme == 'http') &&
          userInfo.isEmpty
      ? origin
      : null;
}

Uri? _validPayPalApprovalUri(String raw) {
  final approval = Uri.tryParse(raw);
  if (approval != null &&
      approval.scheme == 'https' &&
      approval.port == 443 &&
      approval.userInfo.isEmpty &&
      const {
        'www.sandbox.paypal.com',
        'sandbox.paypal.com',
      }.contains(approval.host)) {
    return approval;
  }
  return null;
}

class DonationDetail extends StatefulWidget {
  const DonationDetail({
    super.key,
    required this.api,
    required this.id,
    this.guest,
    this.openedPayPal = false,
  });
  final GiveAidApi api;
  final String id;
  final String? guest;
  final bool openedPayPal;
  @override
  State<DonationDetail> createState() => _DonationDetailState();
}

class _DonationDetailState extends State<DonationDetail>
    with WidgetsBindingObserver {
  bool get isGuest => widget.guest != null;
  String get path =>
      '/api/${isGuest ? 'guest-donations' : 'donations'}/${widget.id}';
  String get paypal => '/api/paypal/donations/${widget.id}';
  late Future<Json> details = load();
  late bool _awaitingPayPalReturn = widget.openedPayPal;
  bool busy = false;
  String? issue;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state != AppLifecycleState.resumed || busy) return;
    if (_awaitingPayPalReturn) {
      action('$paypal/capture', autoCheck: true);
    } else {
      refresh();
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  Future<Json> load() =>
      widget.api.get(path, member: !isGuest, guest: widget.guest);

  void refresh() => setState(() {
    issue = null;
    details = load();
  });

  Future<void> action(
    String endpoint, {
    bool openWallet = false,
    bool autoCheck = false,
  }) async {
    if (busy) return;
    setState(() {
      busy = true;
      if (!autoCheck) issue = null;
    });
    try {
      final response = await widget.api.request(
        endpoint,
        method: 'POST',
        body: {},
        member: !isGuest,
        guest: widget.guest,
      );
      if (!mounted) return;
      if (response is Json) {
        final providerIssue = response.str('issue');
        if (response.str('status') == 'Succeeded') {
          _awaitingPayPalReturn = false;
          setState(() => issue = null);
        } else if (providerIssue.isNotEmpty && !autoCheck) {
          setState(() => issue = providerIssue);
        }
        if (openWallet) {
          final approval = _validPayPalApprovalUri(response.str('approvalUrl'));
          if (approval != null) {
            _awaitingPayPalReturn = true;
            await openExternal(context, approval);
          } else if (providerIssue.isEmpty) {
            setState(
              () => issue =
                  'PayPal returned no approval link. If you already approved the payment, select Check payment.',
            );
          }
        }
      }
    } catch (failure) {
      if (mounted && !autoCheck) setState(() => issue = '$failure');
    } finally {
      if (mounted) {
        setState(() {
          busy = false;
          details = load();
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) => FutureBuilder<Json>(
    future: details,
    builder: (context, snapshot) {
      final updating = busy || snapshot.connectionState != ConnectionState.done;
      final data = snapshot.data;
      return AppPage(
        title: 'Donation',
        actions: [
          IconButton(
            tooltip: 'Refresh donation',
            icon: const Icon(Icons.refresh),
            onPressed: updating ? null : refresh,
          ),
        ],
        body: data != null
            ? receipt(context, data, updating: updating)
            : snapshot.hasError && !updating
            ? PageScroll(
                children: [PageMessage('${snapshot.error}', retry: refresh)],
              )
            : const Center(child: CircularProgressIndicator()),
      );
    },
  );

  Widget receipt(BuildContext context, Json data, {required bool updating}) {
    final row = data.object('donation');
    final payment = data.rows('payments').firstOrNull;
    final status = row.str('status');
    final pending = status == 'Pending';
    final paid = status == 'Paid';
    final wallet = row.str('currency') == 'USD' && pending;
    final open = row.flag('hasOpenAttempt');
    final canCancelOrder = open && payment?.str('status') == 'Created';
    final canOpenWallet = wallet && (row.flag('canPay') || canCancelOrder);
    final canCheck = wallet && open;
    final testPayment = row.flag('isCampaignSandboxTest');
    final confirmedAt = dateLabel(row.str('paidAtUtc'), time: true);
    final donorName = row.str('donorName');
    final signedInMember = !isGuest && widget.api.signedIn;
    final openWallet = updating
        ? null
        : () => action('$paypal/mobile-order', openWallet: true);
    return PageScroll(
      footer: canCheck || canOpenWallet
          ? ActionFooter(
              button: FilledButton.icon(
                onPressed: canCheck
                    ? (updating ? null : () => action('$paypal/capture'))
                    : openWallet,
                icon: Icon(
                  canCheck ? Icons.refresh_rounded : Icons.open_in_new,
                ),
                label: Text(canCheck ? 'Check payment' : 'Open PayPal Sandbox'),
              ),
            )
          : null,
      children: [
        if (paid)
          _ThankYouHeroCard(
            amountText:
                '${money(row.str('amount'), row.str('currency'))} ${row.str('currency')}',
            targetName: row.str('targetName'),
            donorName: donorName,
            donationCode: row.str('donationCode'),
            recipientName: row.str('recipientName'),
            confirmedAt: confirmedAt,
            testPayment: testPayment,
          )
        else
          Panel(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Semantics(
                  liveRegion: true,
                  child: StatusTag(
                    canCheck
                        ? 'Awaiting PayPal confirmation'
                        : canOpenWallet
                        ? 'Ready for PayPal'
                        : statusLabel(status),
                  ),
                ),
                const SizedBox(height: 8),
                Text(
                  '${money(row.str('amount'), row.str('currency'))} ${row.str('currency')}',
                  style: Theme.of(context).textTheme.headlineMedium,
                ),
                Text(
                  row.str('targetName'),
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 8),
                if (row.str('donationCode').isNotEmpty)
                  Text('Reference: ${row.str('donationCode')}'),
                if (row.str('recipientName').isNotEmpty)
                  Text('Recipient: ${row.str('recipientName')}'),
                if (testPayment) const Text('PayPal Sandbox · USD test funds'),
              ],
            ),
          ),
        if (updating)
          const Padding(
            padding: EdgeInsets.only(bottom: 12),
            child: LinearProgressIndicator(
              semanticsLabel: 'Checking donation status',
            ),
          ),
        if (issue != null)
          Semantics(liveRegion: true, child: PageMessage(issue!)),
        if (paid && signedInMember) ...[
          _MemberRecentDonations(api: widget.api, currentId: widget.id),
          const SizedBox(height: 12),
        ],
        if (canOpenWallet || canCheck)
          Panel(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'PayPal Sandbox',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 4),
                Text(
                  canCheck
                      ? 'Complete payment in PayPal Sandbox, then return here — we will confirm automatically (or tap Check payment).'
                      : 'Sign in with your PayPal Personal Sandbox account to approve the payment, then return here.',
                ),
                if (canOpenWallet && canCheck)
                  TextButton.icon(
                    onPressed: openWallet,
                    icon: const Icon(Icons.open_in_new, size: 18),
                    label: const Text('Reopen PayPal Sandbox'),
                  ),
              ],
            ),
          ),
        if (wallet && !canOpenWallet && !canCheck)
          const PageMessage(
            'Payment is currently unavailable for this donation.',
          ),
        if (paid && row.str('programmeSlug').isNotEmpty)
          _ConfirmedCampaignProgress(api: widget.api, donation: row),
        if (paid && row['programmeId'] != null)
          LinkTile(
            icon: Icons.receipt_long_outlined,
            title: 'View campaign use of funds',
            onTap: () => showPage(
              context,
              FundsPage(
                api: widget.api,
                programmeId: row['programmeId']?.toString(),
              ),
            ),
          ),
        if (wallet && canCancelOrder)
          TextButton(
            onPressed: updating ? null : () => action('$paypal/cancel'),
            child: const Text('Cancel uncaptured order'),
          ),
        if (pending && !open)
          TextButton(
            onPressed: updating ? null : () => action('$path/cancel'),
            child: const Text('Cancel unpaid donation'),
          ),
      ],
    );
  }
}

class _ConfirmedCampaignProgress extends StatelessWidget {
  const _ConfirmedCampaignProgress({required this.api, required this.donation});
  final GiveAidApi api;
  final Json donation;
  @override
  Widget build(BuildContext context) => AsyncContent<Json>(
    load: () => api.get(
      '/api/programmes/${Uri.encodeComponent(donation.str('programmeSlug'))}',
    ),
    builder: (campaign) {
      if (campaign.str('id') != donation.str('programmeId')) {
        return const PageMessage('The campaign progress could not be loaded.');
      }
      final raised = double.tryParse(campaign.str('raisedAmount')) ?? 0;
      final target = double.tryParse(campaign.str('targetAmount')) ?? 0;
      final currency = campaign.str('currency', 'USD');
      return Panel(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const SectionTitle('Campaign Progress After Payment'),
            Text(
              campaign.str('title'),
              style: Theme.of(context).textTheme.titleMedium,
            ),
            const SizedBox(height: 8),
            Text(
              'Amount Raised: ${money(campaign.str('raisedAmount'), currency)}',
            ),
            Text(
              'Fundraising Goal: ${money(campaign.str('targetAmount'), currency)}',
            ),
            if (target > 0)
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: LinearProgressIndicator(
                  value: (raised / target).clamp(0, 1).toDouble(),
                ),
              ),
            Text(
              '${campaign.str('successfulDonationCount', '0')} successful donations',
            ),
            TextButton(
              onPressed: () => showPage(
                context,
                CampaignDetail(api: api, slug: campaign.str('slug')),
              ),
              child: const Text('View Campaign and Updates'),
            ),
          ],
        ),
      );
    },
  );
}

class _ThankYouHeroCard extends StatelessWidget {
  const _ThankYouHeroCard({
    required this.amountText,
    required this.targetName,
    required this.donorName,
    required this.donationCode,
    required this.recipientName,
    required this.confirmedAt,
    required this.testPayment,
  });

  final String amountText;
  final String targetName;
  final String donorName;
  final String donationCode;
  final String recipientName;
  final String confirmedAt;
  final bool testPayment;

  @override
  Widget build(BuildContext context) {
    final greeting = donorName.trim().isNotEmpty
        ? 'Thank you, ${donorName.trim()}!'
        : 'Thank you for your generosity!';
    return Container(
      margin: const EdgeInsets.only(bottom: 14),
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
            top: -28,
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
          Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    Container(
                      width: 30,
                      height: 30,
                      decoration: BoxDecoration(
                        color: const Color(0x2E8BE2B0),
                        shape: BoxShape.circle,
                        border: Border.all(color: const Color(0x668BE2B0)),
                      ),
                      child: const Icon(
                        Icons.check_rounded,
                        color: Color(0xFF8BE2B0),
                        size: 17,
                      ),
                    ),
                    Semantics(
                      liveRegion: true,
                      child: Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 10,
                          vertical: 4,
                        ),
                        decoration: BoxDecoration(
                          color: Colors.white.withValues(alpha: 0.14),
                          borderRadius: BorderRadius.circular(999),
                          border: Border.all(
                            color: Colors.white.withValues(alpha: 0.2),
                          ),
                        ),
                        child: const Text(
                          'Payment confirmed',
                          style: TextStyle(
                            color: Colors.white,
                            fontSize: 11.5,
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 10),
                Text(
                  greeting,
                  style: Theme.of(context).textTheme.titleLarge?.copyWith(
                    color: Colors.white,
                    fontWeight: FontWeight.w800,
                    height: 1.2,
                  ),
                ),
                const SizedBox(height: 4),
                Text(
                  'Your $amountText gift for $targetName is confirmed. Thank you for making a real difference.',
                  style: const TextStyle(
                    color: Color(0xFFD6E6DD),
                    fontSize: 13,
                    height: 1.4,
                  ),
                ),
                const SizedBox(height: 10),
                Container(
                  width: double.infinity,
                  padding: const EdgeInsets.symmetric(
                    horizontal: 12,
                    vertical: 10,
                  ),
                  decoration: BoxDecoration(
                    color: Colors.white.withValues(alpha: 0.1),
                    borderRadius: BorderRadius.circular(14),
                    border: Border.all(
                      color: Colors.white.withValues(alpha: 0.16),
                    ),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Text(
                            amountText,
                            style: const TextStyle(
                              color: peach,
                              fontSize: 19,
                              fontWeight: FontWeight.w800,
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              targetName,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              textAlign: TextAlign.end,
                              style: const TextStyle(
                                color: Colors.white,
                                fontSize: 13,
                                fontWeight: FontWeight.w700,
                              ),
                            ),
                          ),
                        ],
                      ),
                      if (donationCode.isNotEmpty) ...[
                        const SizedBox(height: 4),
                        Text(
                          'Reference: $donationCode',
                          style: const TextStyle(
                            color: Color(0xFFC5DDD0),
                            fontSize: 11.5,
                          ),
                        ),
                      ],
                      if (recipientName.isNotEmpty)
                        Text(
                          'Recipient: $recipientName',
                          style: const TextStyle(
                            color: Color(0xFFC5DDD0),
                            fontSize: 11.5,
                          ),
                        ),
                      if (confirmedAt.isNotEmpty)
                        Text(
                          'Confirmed $confirmedAt',
                          style: const TextStyle(
                            color: Color(0xFFC5DDD0),
                            fontSize: 11.5,
                          ),
                        ),
                      if (testPayment)
                        const Text(
                          'PayPal Sandbox · USD test funds',
                          style: TextStyle(color: peach, fontSize: 11.5),
                        ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _MemberRecentDonations extends StatelessWidget {
  const _MemberRecentDonations({
    required this.api,
    required this.currentId,
  });

  final GiveAidApi api;
  final String currentId;

  @override
  Widget build(BuildContext context) {
    return Container(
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
            children: [
              Container(
                width: 34,
                height: 34,
                decoration: BoxDecoration(
                  color: mint,
                  borderRadius: BorderRadius.circular(10),
                ),
                child: const Icon(
                  Icons.history_rounded,
                  color: teal,
                  size: 18,
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  'My Donation History',
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(
                    color: navy,
                    fontWeight: FontWeight.w700,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 10),
          AsyncContent<Json>(
            load: () => api.get(
              '/api/donations',
              query: {'page': '1', 'pageSize': '3'},
              member: true,
            ),
            builder: (data) {
              final rows = data.rows('items');
              if (rows.isEmpty) {
                return const Text(
                  'Your donation has been recorded in your account history.',
                  style: TextStyle(fontSize: 13, color: muted),
                );
              }
              return Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  for (var i = 0; i < rows.length; i++) ...[
                    if (i > 0) const Divider(height: 1, color: edge),
                    InkWell(
                      onTap: rows[i].str('id') == currentId
                          ? null
                          : () => showPage(
                              context,
                              DonationDetail(
                                api: api,
                                id: rows[i].str('id'),
                              ),
                            ),
                      child: Padding(
                        padding: const EdgeInsets.symmetric(vertical: 10),
                        child: Row(
                          children: [
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    rows[i].str('targetName'),
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontSize: 13.5,
                                      fontWeight: FontWeight.w700,
                                      color: navy,
                                    ),
                                  ),
                                  const SizedBox(height: 2),
                                  Text(
                                    dateLabel(
                                      rows[i].str(
                                        'paidAtUtc',
                                        rows[i].str('createdAtUtc'),
                                      ),
                                    ),
                                    style: const TextStyle(
                                      fontSize: 12,
                                      color: muted,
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
                                  money(
                                    rows[i].str('amount'),
                                    rows[i].str('currency', 'USD'),
                                  ),
                                  style: const TextStyle(
                                    fontSize: 14,
                                    fontWeight: FontWeight.w800,
                                    color: teal,
                                  ),
                                ),
                                Text(
                                  statusLabel(rows[i].str('status')),
                                  style: const TextStyle(
                                    fontSize: 11.5,
                                    color: muted,
                                  ),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    ),
                  ],
                ],
              );
            },
          ),
          const SizedBox(height: 10),
          OutlinedButton.icon(
            onPressed: () => showPage(context, DonationList(api: api)),
            icon: const Icon(Icons.receipt_long_outlined, size: 17),
            label: const Text('View all donation history'),
            style: OutlinedButton.styleFrom(
              foregroundColor: teal,
              side: const BorderSide(color: edge),
              backgroundColor: const Color(0xFFFAF7F0),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(14),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
