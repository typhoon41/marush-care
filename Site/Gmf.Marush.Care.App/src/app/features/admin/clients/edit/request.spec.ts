import { FormBuilder } from '@angular/forms';
import { Client, requestFormWith } from './request';

const validWith = (field: 'comments' | 'remarks', length: number) => {
    const client = new Client();
    client[field] = 'a'.repeat(length);
    return requestFormWith(new FormBuilder().nonNullable, client).controls[field].valid;
};

describe('Client card form', () => {
    it.each([
        { field: 'comments', length: 4096, valid: true },
        { field: 'comments', length: 4097, valid: false },
        { field: 'remarks', length: 4096, valid: true },
        { field: 'remarks', length: 4097, valid: false }
    ] as const)('takes $length characters of $field as valid: $valid, like the server', ({ field, length, valid }) => {
        expect(validWith(field, length)).toBe(valid);
    });
});
