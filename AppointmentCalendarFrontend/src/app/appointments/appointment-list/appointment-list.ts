import { Component, OnInit } from '@angular/core';
import { AppointmentService, Appointment } from '../appointment.service';
import { CommonModule, NgFor, NgIf, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'appointment-list',
  standalone: true,
  imports: [CommonModule, FormsModule, NgFor, NgIf, DatePipe],
  templateUrl: './appointment-list.html',
  styleUrls: ['./appointment-list.css']
})
export class AppointmentList implements OnInit {
  appointments: Appointment[] = [];
  upcomingAppointments: Appointment[] = [];
  pastAppointments: Appointment[] = [];

  showModal = false;
  selectedAppointment: Appointment | null = null;
  editMode = false;

  constructor(private service: AppointmentService) {}

  ngOnInit() {
    this.loadAppointments();
  }

  loadAppointments() {
    this.service.getAppointments().subscribe(res => {
      this.appointments = res.sort((a, b) => new Date(a.startDate).getTime() - new Date(b.startDate).getTime());
      const now = new Date();
      this.upcomingAppointments = this.appointments.filter(a => new Date(a.startDate) >= now);
      this.pastAppointments = this.appointments.filter(a => new Date(a.startDate) < now);
    });
  }

  deleteAppointment(id: number) {
    this.service.deleteAppointment(id).subscribe(() => this.loadAppointments());
  }

  openEditModal(app: Appointment) {
    this.selectedAppointment = { ...app };
    this.editMode = true;
    this.showModal = true;
  }

  saveAppointment(syncToGoogle: boolean) {
    if (!this.selectedAppointment) return;

    if (this.editMode) {
      this.service.updateAppointment(this.selectedAppointment, syncToGoogle).subscribe(() => {
        this.loadAppointments();
        this.cancel();
      });
    } else {
      this.service.createAppointment(this.selectedAppointment, syncToGoogle).subscribe(() => {
        this.loadAppointments();
        this.cancel();
      });
    }
  }

  cancel() {
    this.showModal = false;
    this.selectedAppointment = null;
    this.editMode = false;
  }
}
