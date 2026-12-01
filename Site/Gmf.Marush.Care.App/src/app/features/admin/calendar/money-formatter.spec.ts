import { formatMoney } from './money-formatter';

describe('formatMoney', () => {
    it.each([
        { amount: 12500, text: '12.500' },
        { amount: 1500, text: '1.500' },
        { amount: 999, text: '999' },
        { amount: 1234567.6, text: '1.234.568' },
        { amount: 0, text: '0' },
        { amount: -1500, text: '-1.500' }
    ])('shows $amount as $text: "." groups, whole dinars, sr-RS', ({ amount, text }) => {
        expect(formatMoney(amount)).toBe(text);
    });
});
