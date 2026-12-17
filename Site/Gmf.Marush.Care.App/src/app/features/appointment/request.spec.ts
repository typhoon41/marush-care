import { FormControl } from '@angular/forms';
import { PhoneNumber } from '@shared/models/phone-number';
import { PhoneSource } from './sources/phone.source';

const accepts = (phone: string) => new FormControl(phone, PhoneNumber.pattern).valid;

describe('Booking phone pattern', () => {
    it.each(PhoneSource.accepted)('accepts $phone: $reason', ({ phone }) => {
        expect(accepts(phone)).toBe(true);
    });

    it.each(PhoneSource.rejected)('rejects $phone: $reason', ({ phone }) => {
        expect(accepts(phone)).toBe(false);
    });
});
