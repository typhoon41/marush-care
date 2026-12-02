import { FormControl } from '@angular/forms';
import { phonePattern } from './request';
import { PhoneSource } from './sources/phone.source';

const accepts = (phone: string) => new FormControl(phone, phonePattern).valid;

describe('Booking phone pattern', () => {
    it.each(PhoneSource.accepted)('accepts $phone: $reason', ({ phone }) => {
        expect(accepts(phone)).toBe(true);
    });

    it.each(PhoneSource.rejected)('rejects $phone: $reason', ({ phone }) => {
        expect(accepts(phone)).toBe(false);
    });
});
