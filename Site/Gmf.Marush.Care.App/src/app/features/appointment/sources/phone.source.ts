export class PhoneSource {
    static readonly accepted = [
        { phone: '064123456', reason: '06 followed by 7 digits' },
        { phone: '0641234567', reason: '06 followed by 8 digits' },
        { phone: '+1234567890', reason: '+ followed by 10 digits' },
        { phone: '+381641234567', reason: '+ followed by 12 digits' },
        { phone: '+1234567890123', reason: '+ followed by 13 digits' },
        { phone: '', reason: 'empty, left to the required validator' }
    ];

    static readonly rejected = [
        { phone: '06412345', reason: '06 with 6 digits' },
        { phone: '06412345678', reason: '06 with 9 digits' },
        { phone: '0123', reason: 'not starting with 06' },
        { phone: '0111234567', reason: 'not starting with 06' },
        { phone: '+123456789', reason: '+ with 9 digits' },
        { phone: '+12345678901234', reason: '+ with 14 digits' },
        { phone: '0641234567abc', reason: 'trailing text, anchored at the end' },
        { phone: 'abc+38164123456', reason: 'leading text, anchored at the start' },
        { phone: '064 123 4567', reason: 'spaces' },
        { phone: '+381 64 1234567', reason: 'spaces' }
    ];
}
