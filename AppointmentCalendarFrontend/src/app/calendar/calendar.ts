import { Component, ViewChild } from '@angular/core';
import { CommonModule, NgFor, NgIf, DatePipe } from '@angular/common';
import { FullCalendarModule, FullCalendarComponent } from '@fullcalendar/angular';
import dayGridPlugin from '@fullcalendar/daygrid';
import timeGridPlugin from '@fullcalendar/timegrid';
import interactionPlugin from '@fullcalendar/interaction';
import { AppointmentService, Appointment } from '../appointments/appointment.service';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-calendar',
  standalone: true,
  imports: [CommonModule, FullCalendarModule, FormsModule, NgFor, NgIf, DatePipe],
  templateUrl: './calendar.html',
  styleUrls: ['./calendar.css']
})
export class Calendar {
  @ViewChild('fullcalendar') calendarComponent!: FullCalendarComponent;

  calendarOptions: any;
  showModal = false;
  newAppointment: Appointment = { title: '', description: '', startDate: '', endDate: '' };
  selectedEvent: any = null;
  formEditable = true;
  viewMode: 'detail' | 'edit' = 'edit';

  constructor(private appointmentService: AppointmentService) {
    this.calendarOptions = {
      initialView: 'dayGridMonth',
      plugins: [dayGridPlugin, timeGridPlugin, interactionPlugin],
      headerToolbar: {
        left: 'prev,next today',
        center: 'title',
        right: 'dayGridMonth,timeGridWeek,timeGridDay'
      },
      events: [],
      selectable: true,
      select: this.handleDateSelect.bind(this),
      eventClick: this.handleEventClick.bind(this),
      displayEventTime: true,
      themeSystem: 'standard',
      eventColor: '#4CAF50',
      timeZone: 'local'
    };

    this.loadAppointments();
  }

  loadAppointments() {
    this.appointmentService.getAppointments().subscribe(events => {
      const calendarApi = this.calendarComponent?.getApi();
      if (!calendarApi) return;
      calendarApi.removeAllEvents();
      events.forEach(e => {
        calendarApi.addEvent({
          id: String(e.id),
          title: e.title,
          start: new Date(e.startDate),
          end: new Date(e.endDate),
          extendedProps: { description: e.description },
          backgroundColor: '#4CAF50',
          borderColor: '#388E3C'
        });
      });
    });
  }

  handleDateSelect(selectInfo: any) {
    const start = new Date(selectInfo.start);
    const end = new Date(start);
    end.setHours(end.getHours() + 1);

    this.showModal = true;
    this.formEditable = true;
    this.viewMode = 'edit';
    this.newAppointment = {
      title: '',
      description: '',
      startDate: this.formatForInput(start),
      endDate: this.formatForInput(end)
    };
  }

  handleEventClick(clickInfo: any) {
    this.showModal = true;
    this.formEditable = false;
    this.viewMode = 'detail';
    this.selectedEvent = clickInfo.event;

    this.newAppointment = {
      id: Number(clickInfo.event.id),
      title: clickInfo.event.title,
      description: clickInfo.event.extendedProps.description,
      startDate: this.formatForInput(new Date(clickInfo.event.start)),
      endDate: this.formatForInput(new Date(clickInfo.event.end))
    };
  }

  enableEdit() {
    this.formEditable = true;
    this.viewMode = 'edit';
  }

  saveAppointment() {
    const calendarApi = this.calendarComponent.getApi();

    const startDateTime = new Date(this.newAppointment.startDate);
    const endDateTime = new Date(this.newAppointment.endDate);

    this.newAppointment.startDate = startDateTime.toISOString();
    this.newAppointment.endDate = endDateTime.toISOString();

    if (this.newAppointment.id) {
      this.appointmentService.updateAppointment(this.newAppointment).subscribe(updated => {
        const event = calendarApi.getEventById(String(updated.id));
        if (event) {
          event.setProp('title', updated.title);
          event.setStart(new Date(updated.startDate));
          event.setEnd(new Date(updated.endDate));
          event.setExtendedProp('description', updated.description);
        }
        this.cancelAppointment();
      });
    } else {
      this.appointmentService.createAppointment(this.newAppointment).subscribe(saved => {
        calendarApi.addEvent({
          id: String(saved.id),
          title: saved.title,
          start: new Date(saved.startDate),
          end: new Date(saved.endDate),
          extendedProps: { description: saved.description },
          backgroundColor: '#4CAF50',
          borderColor: '#388E3C'
        });
        this.cancelAppointment();
      });
    }
  }

  deleteAppointment() {
    if (!this.newAppointment.id) return;
    const calendarApi = this.calendarComponent.getApi();
    this.appointmentService.deleteAppointment(this.newAppointment.id).subscribe(() => {
      const event = calendarApi.getEventById(String(this.newAppointment.id));
      if (event) event.remove();
      this.cancelAppointment();
    });
  }

  cancelAppointment() {
    this.showModal = false;
    this.selectedEvent = null;
    this.formEditable = true;
    this.viewMode = 'edit';
    this.newAppointment = { title: '', description: '', startDate: '', endDate: '' };
  }

  formatForInput(date: Date): string {
    const pad = (n: number) => n.toString().padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }
}
