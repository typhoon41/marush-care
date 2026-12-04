export class TimeIntervalSource {
    static readonly placements = [
        {
            start: '18:00',
            end: '22:00',
            behavior: 'fits slots 28..44 with a 16-slot span and no violation',
            placement: {
                range: '18:00-22:00',
                complete: true,
                startSlot: 28,
                endSlot: 44,
                span: 16,
                classes: 'entry-top-28 entry-span-16',
                orderViolation: false,
                durationViolation: false
            }
        },
        {
            start: '17:45',
            end: '22:00',
            behavior: 'exceeds the 16-slot maximum',
            placement: { span: 17, durationViolation: true }
        },
        {
            start: '18:00',
            end: '22:15',
            behavior: 'is not flagged because the end clamps to the grid edge',
            placement: { endSlot: 44, span: 16, durationViolation: false }
        },
        {
            start: '14:10',
            end: '15:10',
            behavior: 'is not flagged although it is off the quarter-hour grid',
            placement: { startSlot: 12, endSlot: 16, orderViolation: false, durationViolation: false }
        },
        {
            start: '12:00',
            end: '12:00',
            behavior: 'is a zero-length order violation drawn one slot high',
            placement: { orderViolation: true, renderedSpan: 1, classes: 'entry-top-4 entry-span-1' }
        },
        {
            start: '13:00',
            end: '12:00',
            behavior: 'is a reversed order violation drawn one slot high',
            placement: { span: -4, orderViolation: true, renderedSpan: 1 }
        },
        {
            start: '09:00',
            end: '23:30',
            behavior: 'clamps to the grid edges outside opening hours',
            placement: { startSlot: 0, endSlot: 44, span: 44, durationViolation: true }
        }
    ];
}
