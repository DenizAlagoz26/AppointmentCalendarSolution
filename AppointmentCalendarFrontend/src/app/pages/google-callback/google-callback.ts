import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'google-callback',
  standalone: true,
  template: `
    <div style="text-align:center; margin-top:50px;">
      <h2>Processing login...</h2>
    </div>
  `
})
export class GoogleCallback implements OnInit {
  constructor(private router: Router, private http: HttpClient) {}

  ngOnInit() {
    const params = new URLSearchParams(window.location.search);
    const code = params.get('code');
    const state = params.get('state'); 

    if (code && state) {
      
      const url = `https://localhost:7278/api/googleauth/token`;
      const body = { code, state };

      this.http.post(url, body).subscribe({
        next: (res) => {
          console.log('Token alındı:', res);
          alert('Google hesabı başarıyla bağlandı!');
          this.router.navigate(['/']);
        },
        error: (err) => {
          console.error('Login başarısız:', err);
          if (err.error?.details) {
            alert(`Login başarısız: ${err.error.message}\nDetay: ${err.error.details}`);
          } else {
            alert('Login başarısız, konsolu kontrol et.');
          }
        }
      });
    } else {
      console.error('Eksik parametre: code veya state yok');
      alert('Eksik parametre: code veya state yok');
    }
  }
}
