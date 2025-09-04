import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Appointment {
  id?: number;
  title: string;
  description?: string;
  startDate: string;
  endDate: string;
  googleEventId?: string;
  googleCalendarId?: string;
}

@Injectable({ providedIn: 'root' })
export class AppointmentService {
  private apiUrl = 'https://localhost:7278/api/appointments';
  private userId = 1; 

  constructor(private http: HttpClient) {}

  getAppointments(): Observable<Appointment[]> {
    return this.http.get<Appointment[]>(`${this.apiUrl}?userId=${this.userId}`);
  }

  createAppointment(appointment: Appointment, syncToGoogle = false): Observable<Appointment> {
    return this.http.post<Appointment>(
      `${this.apiUrl}?userId=${this.userId}`,
      { ...appointment, syncToGoogle }
    );
  }

  updateAppointment(appointment: Appointment, syncToGoogle = false): Observable<Appointment> {
    if (!appointment.id) throw new Error("Randevu güncelleme için 'id' gerekli.");
    return this.http.put<Appointment>(
      `${this.apiUrl}/${appointment.id}?userId=${this.userId}`,
      { ...appointment, syncToGoogle }
    );
  }

  deleteAppointment(id: number) {
    return this.http.delete(`${this.apiUrl}/${id}?userId=${this.userId}`);
  }

  getPastAppointments(): Observable<Appointment[]> {
    return new Observable(subscriber => {
      this.getAppointments().subscribe(all => {
        const now = new Date();
        subscriber.next(all.filter(a => new Date(a.startDate) < now));
        subscriber.complete();
      });
    });
  }

  getUpcomingAppointments(): Observable<Appointment[]> {
    return new Observable(subscriber => {
      this.getAppointments().subscribe(all => {
        const now = new Date();
        subscriber.next(all.filter(a => new Date(a.startDate) >= now));
        subscriber.complete();
      });
    });
  }
}
