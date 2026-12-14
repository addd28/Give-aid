import 'package:flutter_test/flutter_test.dart';
import 'package:giveaid_mobile/money.dart';
import 'package:giveaid_mobile/ui.dart' show dateLabel;
import 'package:giveaid_mobile/volunteer.dart' show applicationStatus;

void main() {
  test('USD uses exact cents, grouping, and two decimal places', () {
    expect(money('1250'), r'$1,250.00');
    expect(money('0.01'), r'$0.01');
    expect(money('-1250.5'), '−\$1,250.50');
    expect(money('9999999999999999.99'), r'$9,999,999,999,999,999.99');
    expect(
      amountCents('9999999999999999.99'),
      BigInt.parse('999999999999999999'),
    );
    expect(money('125000.00', 'VND'), 'VND 125,000.00');
  });

  test('Donation payload is a positive canonical decimal string', () {
    expect(donationAmount('25.5'), '25.50');
    expect(donationAmount('18,50'), '18.50');
    expect(donationAmount(' 00025.00 '), '25.00');
    expect(donationAmount('0.01'), '0.01');
    for (final invalid in [
      '',
      '0',
      '-1',
      '1.001',
      '1e2',
      'NaN',
      '1,000.00',
      '1,000',
      '10000000000000000',
    ]) {
      expect(donationAmount(invalid), isNull, reason: invalid);
    }
  });

  test('Invalid recorded values are not silently rounded or converted', () {
    expect(money(''), 'Not available');
    expect(money('1.999'), 'Not available');
    expect(money('100', 'VND'), 'VND 100.00');
    expect(money('100', 'USD'), r'$100.00');
  });

  test('Dates use US month order and twelve hour Vietnam time', () {
    expect(dateLabel('2026-11-30T05:04:00Z'), 'Nov 30, 2026');
    expect(
      dateLabel('2026-11-30T05:04:00Z', time: true),
      'Nov 30, 2026 · 12:04 PM (UTC+7)',
    );
    expect(
      dateLabel('2026-11-29T17:04:00Z', time: true),
      'Nov 30, 2026 · 12:04 AM (UTC+7)',
    );
  });

  test('Volunteer decisions match the website labels', () {
    expect(applicationStatus('Screened'), 'Shortlisted');
    expect(applicationStatus('Accepted'), 'Selected');
    expect(applicationStatus('Rejected'), 'Not Selected');
    expect(applicationStatus('InterviewScheduled'), 'Interview Scheduled');
  });
}
