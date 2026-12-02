import { formatMoney } from './money-formatter';
import { MoneyFormatterSource } from './sources/money-formatter.source';

describe('formatMoney', () => {
    it.each(MoneyFormatterSource.amounts)('shows $amount as $text: "." groups, whole dinars, sr-RS', ({ amount, text }) => {
        expect(formatMoney(amount)).toBe(text);
    });
});
