export interface Booking {
  id: number;
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
  createdAt: string;
  canCancel: boolean;
}

export interface CreateBooking {
  roomId: number;
  title: string;
  startTime: string;
  endTime: string;
}
