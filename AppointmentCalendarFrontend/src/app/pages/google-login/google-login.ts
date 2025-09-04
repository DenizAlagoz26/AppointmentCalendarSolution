import { Component } from '@angular/core';

@Component({
  selector: 'google-login',
  standalone: true,
  template: `
    <div style="margin-top:50px; text-align:center;">
      <h2>Login with Google</h2>
      <button (click)="login()" style="padding:10px 20px; font-size:16px;">
        Sign in with Google
      </button>
    </div>
  `
})
export class GoogleLogin {
  login() {
  const clientId = '60536321768-sau6mdfqoqq4lh2gsoiurdoc37qmvdgv.apps.googleusercontent.com';
  const redirectUri = 'http://localhost:4200/google-callback';
  const scope = 'email profile openid';
  const responseType = 'code';
  const state = '1'; 

  const url = `https://accounts.google.com/o/oauth2/v2/auth?client_id=${clientId}&redirect_uri=${redirectUri}&response_type=${responseType}&scope=${scope}&state=${state}&access_type=offline&prompt=consent`;
  
  window.location.href = url;
}
}
