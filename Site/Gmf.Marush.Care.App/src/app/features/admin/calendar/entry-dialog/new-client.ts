/** A first-time client typed into the entry dialog, created together with the entry. */
export class NewClient {
    static readonly fromTypedName = (typedName: string): NewClient => {
        const [name = '', ...surname] = typedName.trim().split(/\s+/u);
        return Object.assign(new NewClient(), { name, surname: surname.join(' ') });
    };

    name = '';
    surname = '';
    phone = '';
}
