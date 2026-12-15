import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { Card } from 'primeng/card';
import { I18n } from '../../../core/i18n/i18n';
import { Room } from '../room.model';

@Component({
  selector: 'app-room-grid',
  imports: [RouterLink, Card, ButtonDirective],
  templateUrl: './room-grid.html',
  styleUrl: './room-grid.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoomGrid {
  readonly rooms = input.required<readonly Room[]>();
  readonly date = input<string>();
  readonly bookable = input(false);
  readonly book = output<{ room: Room; trigger: HTMLButtonElement }>();
  protected readonly i18n = inject(I18n);
}
