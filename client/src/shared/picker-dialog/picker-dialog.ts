import { ChangeDetectionStrategy, Component, ElementRef, input, viewChild } from '@angular/core';
import { icons } from '../icons';

// Unique per instance, so aria-labelledby points at the right heading when a page has several dialogs
let nextId = 0;

// A modal frame for a "pick one of many" list: heading, close button, fixed height.
// The content comes from the parent (<ng-content>) and decides itself what scrolls.
//
// A native <dialog> opened with showModal() gives for free what a hand-made overlay would need code for:
// focus stays inside, the page behind is inert, Esc closes it, and on close the focus goes back
// to the element that opened it. DaisyUI's .modal styles it and locks the page scroll while open.
//
// Place it OUTSIDE any <form>: it contains its own <form method="dialog"> (the backdrop),
// and HTML doesn't allow nested forms.
@Component({
  selector: 'app-picker-dialog',
  imports: [],
  templateUrl: './picker-dialog.html',
  styleUrl: './picker-dialog.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PickerDialog {
  readonly heading = input.required<string>();

  protected readonly icons = icons;

  protected readonly headingId = `picker-dialog-heading-${nextId++}`;

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  open() {
    this.dialog().nativeElement.showModal();
  }

  close() {
    this.dialog().nativeElement.close();
  }
}
