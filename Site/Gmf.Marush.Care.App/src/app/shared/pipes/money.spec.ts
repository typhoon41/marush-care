import { Money } from './money';

describe('Money pipe', () => {
    const money = new Money();

    it.each([
        { value: 12500, text: '12.500' },
        { value: 3500, text: '3.500' },
        { value: 1234567, text: '1.234.567' },
        { value: 999, text: '999' },
        { value: '12500', text: '12.500' },
        { value: 0, text: '' },
        { value: '', text: '' },
        { value: 1234.5, text: '1.234.5' },
        { value: -12500, text: '-12.500' },
        { value: '3.500 - 4.000', text: '3.500 - 4.000' }
    ])('shows $value as $text', ({ value, text }) => {
        expect(money.transform(value)).toBe(text);
    });
});
