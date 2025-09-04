import { Component } from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <nav class="navbar">
      <div class="nav-container">
        <div class="nav-logo">📅 AppointmentApp</div>
        <div class="nav-links">
          <a routerLink="/calendar" routerLinkActive="active-link">Takvim</a>
          <a routerLink="/appointments" routerLinkActive="active-link">Randevu Listesi</a>
        </div>
      </div>
    </nav>

    <main class="main-content">
      <router-outlet></router-outlet>
    </main>
  `,
  styleUrls: ['./app.css'] 
})
export class App {}
