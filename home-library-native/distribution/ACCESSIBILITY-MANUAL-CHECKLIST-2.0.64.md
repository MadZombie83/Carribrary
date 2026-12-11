# Manual accessibility test checklist — 2.0.64

Use a test library with fake data. Do not use real borrower data. Run this after the automated scan. This checklist does not replace legal ADA review.

**Pages:** Welcome `/`; Borrower sign-in `/account/`; Account deletion help `/account/delete-help`; Personal reading `/reading/<private link>`; Server Help `/help.html`; Quick start `/quick-start.html`; Administrator Dashboard, Catalog, and Settings & Tools; public catalog and request dialog.

## Keyboard only

Do not use a mouse or touch screen.

- [ ] A visible focus ring appears on each control, in visual order.
- [ ] `Enter` opens links. `Enter` or `Space` activates buttons. Arrow keys change select values.
- [ ] `Escape` closes menus and dialogs. No control traps focus.
- [ ] The mobile menu opens, closes, and returns focus to its button.
- [ ] The page does not scroll sideways at 390 px and 1440 px width.

## Skip links

- [ ] On first `Tab`, the skip link appears. `Enter` moves focus to the main content, and the next `Tab` enters it.
- [ ] Test Welcome, Borrower sign-in, Server Help, Quick start, Personal reading, and Public catalog at phone and desktop width.

## Dialogs

Open each dialog with the keyboard only. Close it with `Escape`.

- [ ] The dialog has an announced name.
- [ ] Focus moves into the dialog. `Tab` and `Shift+Tab` stay inside, and the page behind cannot be used.
- [ ] `Escape` closes the dialog. Focus returns to the button that opened it.

Test these dialogs:

- [ ] Administrator: Add book, Scan, Help, Lending, and Requests.
- [ ] Public catalog: Request a book.
- [ ] Personal reading: Edit, request, renew, cancel, private vault, annual goal, and book details.
- [ ] Welcome: Library access help.

## Screen reader

Use NVDA, JAWS, VoiceOver, or TalkBack. Test at least one browser and one screen reader.

- [ ] The page title is announced. The main heading is the first heading and is announced when reached.
- [ ] The page has one main landmark. If a landmark type appears more than once, each has a unique name.
- [ ] Headings are in logical order, without skipped levels. No focus trap.
- [ ] The skip link is announced and works.
- [ ] Every button and link has a clear name. Icon-only buttons have a name.
- [ ] Every form field has a label. Error and status messages are announced.
- [ ] The reading edit dialog announces the book title. No dialog opens without a name.

## Android TalkBack

- [ ] The library name and section headings are announced as headings.
- [ ] The scanner camera preview says: “Camera preview. Point the camera at a barcode.”
- [ ] All scan controls are reachable and have clear names.

Record the browser, screen reader and version, page, result, and a short note for each failure. Fix failures and repeat the failed check.
