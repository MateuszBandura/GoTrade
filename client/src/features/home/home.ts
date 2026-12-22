import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { icons } from '../../shared/icons';

// Landing page for guests (guestGuard sends logged-in users to /listings)
@Component({
  selector: 'app-home',
  imports: [RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home {
  protected readonly steps = [
    {
      icon: icons.clipboardDocumentList,
      title: 'Dodaj, co masz i czego szukasz',
      text: 'Shiny, kostium, Dynamax, tło - opisz Pokemona tak dokładnie, jak chcesz.',
    },
    {
      icon: icons.arrowsRightLeft,
      title: 'Dostań dopasowania',
      text: 'Pokażemy trenerów, którzy mają to, czego szukasz, i szukają tego, co masz.',
    },
    {
      icon: icons.chatBubbleLeftRight,
      title: 'Umów się i wymień',
      text: 'Ustal szczegóły na czacie i spotkajcie się w Poznaniu.',
    },
  ];
}
