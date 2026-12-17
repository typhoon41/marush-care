export class CalendarEntry {
    id: string = '';
    appointmentId: string = '';
    date: string = '';
    startTime: string = '';
    endTime: string = '';
    notes?: string;
    money?: number;
    treatments: string[] = [];
    clientName: string = '';
    treatmentTitles: string[] = [];
    bookedOnline = false;
    clientHasEmail = false;
}
