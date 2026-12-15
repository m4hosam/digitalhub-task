import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Card } from 'primeng/card';
import { I18n } from '../../../core/i18n/i18n';
import { Room } from '../room.model';

@Component({
  selector: 'app-room-grid',
  imports: [RouterLink, Card],
  templateUrl: './room-grid.html',
  styleUrl: './room-grid.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoomGrid {
  readonly rooms = input.required<readonly Room[]>();
  readonly date = input<string>();
  protected readonly i18n = inject(I18n);
}
