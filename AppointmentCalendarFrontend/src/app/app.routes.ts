import { Routes } from '@angular/router';
import { GoogleLogin } from './pages/google-login/google-login';
import { GoogleCallback } from './pages/google-callback/google-callback';
import { Calendar } from './calendar/calendar';
import { AppointmentList } from './appointments/appointment-list/appointment-list';

export const routes: Routes = [
  { path: '', redirectTo: '/google-login', pathMatch: 'full' },
  { path: 'google-login', component: GoogleLogin },
  { path: 'google-callback', component: GoogleCallback },
  { path: 'calendar', component: Calendar },
  { path: 'appointments', component: AppointmentList }
];
