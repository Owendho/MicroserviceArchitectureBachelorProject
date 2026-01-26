import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  tags: {
    test_type: 'reliability_chaos_test', // Updated to reflect the new test intent
    environment: 'dev_docker',
    service: 'account_service',
  },
  stages: [
    { duration: '1m', target: 100 },  // Ramp-up to steady state
    { duration: '2m', target: 100 },  // Longer steady state to allow for fault injection
    { duration: '1m', target: 50 },    // Ramp-down
  ],
  thresholds: {
    // Performance: 95% of requests must be under 500ms
    'http_req_duration{name:UpdateUserInfo}': ['p(95)<500'],
    
    // Reliability: We allow a slightly higher error rate (5%) ONLY if we are doing chaos injection
    // Otherwise, keep this at 'rate<0.01'
    http_req_failed: ['rate<0.05'], 
    
    // Scalability: Ensure throughput remains consistent
    http_reqs: ['count>5000'], 
  },
};

export default function () {
  const url = 'http://accountservice:8080/Account/UpdateUserInfo';

  const payload = JSON.stringify({
    userId: "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    weight: Math.floor(Math.random() * (120 - 50 + 1) + 50),
    height: Math.floor(Math.random() * (210 - 150 + 1) + 150),
    heartRateMax: 190
  });

  const params = {
    headers: { 'Content-Type': 'application/json' },
    tags: { name: 'UpdateUserInfo' }, // Tagging the request for Grafana filtering
  };

  const res = http.post(url, payload, params);

  // --- ENHANCED CHECK LOGIC FOR RELIABILITY/CHAOS ---
  
  const success = check(res, {
    'status is 200': (r) => r.status === 200,
    'message is valid': (r) => {
      // Only attempt to parse JSON if the status is 200
      try {
        return r.status === 200 && r.json().message === "Message published to RabbitMQ!";
      } catch (e) {
        return false;
      }
    },
  }, { name: 'UpdateUserInfoCheck' });

  // If the check fails (e.g., during a RabbitMQ outage)
  if (!success) {
    if (res.status >= 500) {
      // Log server-side crashes or dependency failures
      console.warn(`SERVICE ERROR: Status ${res.status} received. Check AccountService logs for RabbitMQ connection errors.`);
    } else if (res.status === 0) {
      // Log network-level failures (e.g., Pumba killing the network)
      console.error(`NETWORK ERROR: Connection refused/timeout. Check if container is running.`);
    } else {
      console.warn(`UNEXPECTED RESPONSE: Status ${res.status}, Body: ${res.body}`);
    }
  }

  // Use a random sleep to simulate more realistic user behavior (0.5s to 1.5s)
  sleep(Math.random() * 1 + 0.5); 
}