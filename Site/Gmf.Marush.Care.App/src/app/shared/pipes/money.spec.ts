import { Money } from './money';
import { MoneySource } from './sources/money.source';

describe('Money pipe', () => {
    const money = new Money();

    it.each(MoneySource.displays)('shows $value as $text', ({ value, text }) => {
        expect(money.transform(value)).toBe(text);
    });
});
