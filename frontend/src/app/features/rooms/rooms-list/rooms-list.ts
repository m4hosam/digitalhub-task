import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { BehaviorSubject, switchMap } from 'rxjs';
import { loadState, LoadState } from '../../../core/api/load-state';
import { I18n } from '../../../core/i18n/i18n';
import { ErrorMessage } from '../../../shared/error-message/error-message';
import { Loading } from '../../../shared/loading/loading';
import { Room } from '../room.model';
import { RoomGrid } from '../room-grid/room-grid';
import { RoomsService } from '../rooms.service';

@Component({
  selector: 'app-rooms-list',
  imports: [RouterLink, ButtonDirective, RoomGrid, ErrorMessage, Loading],
  templateUrl: './rooms-list.html',
  styleUrl: './rooms-list.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoomsList {
  private readonly rooms = inject(RoomsService);
  private readonly reload = new BehaviorSubject<void>(undefined);
  protected readonly i18n = inject(I18n);
  protected readonly state = toSignal(
    this.reload.pipe(switchMap(() => loadState(this.rooms.list()))),
    { initialValue: { status: 'loading' } as LoadState<readonly Room[]> },
  );

  protected retry(): void {
    this.reload.next();
  }
}
