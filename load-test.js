import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  discardResponseBodies: false, // Set to true if you don't need to check the JSON body
  noConnectionReuse: false,     // Ensure this is false (it's false by default)
  stages: [
    { duration: '30s', target: 20 }, 
    { duration: '1m', target: 50 }, 
    { duration: '30s', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.1'], // Error rate must be less than 10%
    http_req_duration: ['p(95)<1000'], // 95% of requests must be under 1s
  },
};



export default function () {
// Internal Docker network alias
const url = 'http://accountservice:8080/Account/UpdateUserInfo';

  const payload = JSON.stringify({
    userId: "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    weight: Math.floor(Math.random() * (120 - 50 + 1) + 50),
    height: Math.floor(Math.random() * (210 - 150 + 1) + 150),
    heartRateMax: 190
  });

  const params = {
    headers: { 'Content-Type': 'application/json' },
  };

  const res = http.post(url, payload, params);

  // Guard against failed requests to prevent "GoError: body is null"
  if (res.status === 200) {
    check(res, {
      'status is 200': (r) => r.status === 200,
      'has correct message': (r) => r.json().message === "Message published to RabbitMQ!",
    });
  } else {
    // This will show you exactly what's failing in the console
    console.warn(`Request failed! Status: ${res.status}, Error: ${res.error}`);
    check(res, { 'request successful': (r) => r.status === 200 });
  }

  sleep(1); 
}