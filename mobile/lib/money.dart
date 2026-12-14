/// Decimal(18,2) amounts are parsed as integer cents, never binary doubles.
BigInt? amountCents(String raw, {bool signed = false}) {
  final value = raw.trim();
  final pattern = signed
      ? RegExp(r'^-?\d{1,16}(\.\d{1,2})?$')
      : RegExp(r'^\d{1,16}(\.\d{1,2})?$');
  if (!pattern.hasMatch(value)) return null;
  final negative = value.startsWith('-');
  final parts = (negative ? value.substring(1) : value).split('.');
  final cents =
      BigInt.parse(parts[0]) * BigInt.from(100) +
      BigInt.parse(parts.length == 1 ? '0' : parts[1].padRight(2, '0'));
  return negative ? -cents : cents;
}

/// Accept a decimal comma from mobile keyboards, without accepting grouping.
String? donationAmount(String raw) {
  final cents = amountCents(raw.trim().replaceAll(',', '.'));
  if (cents == null || cents <= BigInt.zero) return null;
  return '${cents ~/ BigInt.from(100)}.${(cents % BigInt.from(100)).toString().padLeft(2, '0')}';
}

String money(String raw, [String currency = 'USD']) {
  final cents = amountCents(raw, signed: true);
  if (cents == null) return 'Not available';
  final absolute = cents.abs();
  final whole = (absolute ~/ BigInt.from(100)).toString().replaceAllMapped(
    RegExp(r'\B(?=(\d{3})+(?!\d))'),
    (_) => ',',
  );
  final fraction = (absolute % BigInt.from(100)).toString().padLeft(2, '0');
  final sign = cents.isNegative ? '−' : '';
  return currency == 'USD'
      ? '$sign\$$whole.$fraction'
      : '$sign$currency $whole.$fraction';
}
