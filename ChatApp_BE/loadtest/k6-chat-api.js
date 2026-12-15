import http from 'k6/http';
import { check, fail, sleep } from 'k6';

const BASE_URL = (__ENV.BASE_URL || 'http://localhost:5002').replace(/\/+$/, '');
const USERNAME = __ENV.TEST_USERNAME;
const PASSWORD = __ENV.TEST_PASSWORD;
const CONVERSATION_ID = __ENV.CONVERSATION_ID ? Number(__ENV.CONVERSATION_ID) : null;
const AUTH_VUS = Number(__ENV.AUTH_VUS || 2);
const SLEEP_SECONDS = Number(__ENV.SLEEP_SECONDS || 1);
const DURATION = __ENV.DURATION || '2m';
const RAMP_UP = __ENV.RAMP_UP || '30s';
const RAMP_DOWN = __ENV.RAMP_DOWN || '30s';
const MAX_VUS = Number(__ENV.MAX_VUS || 20);
const SEND_MESSAGES = (__ENV.SEND_MESSAGES || 'true').toLowerCase() !== 'false';
const MESSAGE_PREFIX = __ENV.MESSAGE_PREFIX || 'k6 perf';

const scenarios = {
  chat_flow: {
    executor: 'ramping-vus',
    startVUs: 0,
    stages: [
      { duration: RAMP_UP, target: MAX_VUS },
      { duration: DURATION, target: MAX_VUS },
      { duration: RAMP_DOWN, target: 0 },
    ],
    exec: 'chatFlow',
    tags: { scenario: 'chat_flow' },
  },
};

if (AUTH_VUS > 0) {
  scenarios.auth_flow = {
    executor: 'constant-vus',
    vus: AUTH_VUS,
    duration: DURATION,
    exec: 'authFlow',
    tags: { scenario: 'auth_flow' },
  };
}

export const options = {
  scenarios: scenarios,
  thresholds: {
    http_req_failed: ['rate<0.01'],
    checks: ['rate>0.99'],
    'http_req_duration{name:login}': ['p(95)<800'],
    'http_req_duration{name:recent_conversations}': ['p(95)<500'],
    'http_req_duration{name:get_messages}': ['p(95)<500'],
    'http_req_duration{name:send_message}': ['p(95)<800'],
  },
};

function jsonHeaders(token) {
  const headers = { 'Content-Type': 'application/json' };
  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }
  return headers;
}

function login(username, password) {
  return http.post(
    `${BASE_URL}/api/v1/auth/login`,
    JSON.stringify({ username: username, password: password }),
    { headers: jsonHeaders(), tags: { name: 'login' } }
  );
}

function requireCredentials() {
  if (!USERNAME || !PASSWORD) {
    fail('Thiếu TEST_USERNAME/TEST_PASSWORD. Ví dụ: k6 run -e TEST_USERNAME=alice -e TEST_PASSWORD=secret ChatApp_BE/loadtest/k6-chat-api.js');
  }
}

function parseJson(res) {
  try {
    return res.json();
  } catch (e) {
    return null;
  }
}

export function setup() {
  requireCredentials();

  const loginRes = login(USERNAME, PASSWORD);
  const loginBody = loginRes.status === 200 ? parseJson(loginRes) : null;
  const token = loginBody && loginBody.dt ? loginBody.dt.token : null;

  if (!token) {
    fail(`Login thất bại (HTTP ${loginRes.status}). Kiểm tra TEST_USERNAME/TEST_PASSWORD và server tại ${BASE_URL}.`);
  }

  let conversationId = CONVERSATION_ID;
  if (!conversationId) {
    const recentRes = http.get(`${BASE_URL}/api/conversations/recent?limit=1`, {
      headers: jsonHeaders(token),
      tags: { name: 'recent_conversations' },
    });

    if (recentRes.status !== 200) {
      fail(`Không lấy được conversations/recent (HTTP ${recentRes.status}).`);
    }

    const recentBody = parseJson(recentRes);
    const items = recentBody ? recentBody.dt : null;
    if (!items || items.length === 0) {
      fail('Tài khoản test chưa có conversation nào. Truyền CONVERSATION_ID hoặc seed dữ liệu trước.');
    }
    conversationId = items[0].id;
  }

  console.log(
    `k6 target=${BASE_URL} conversationId=${conversationId} maxVus=${MAX_VUS} authVus=${AUTH_VUS} sendMessages=${SEND_MESSAGES}`
  );
  return { token: token, conversationId: conversationId, userId: loginBody.dt.userId };
}

function getRecentConversations(token) {
  const res = http.get(`${BASE_URL}/api/conversations/recent?limit=10`, {
    headers: jsonHeaders(token),
    tags: { name: 'recent_conversations' },
  });
  check(res, {
    'recent_conversations status 200': (r) => r.status === 200,
    'recent_conversations envelope ec=0': (r) => {
      const body = parseJson(r);
      return body !== null && body.ec === 0;
    },
  });
  return res;
}

function getMessages(token, conversationId) {
  const res = http.get(`${BASE_URL}/api/chat/${conversationId}/messages?limit=20`, {
    headers: jsonHeaders(token),
    tags: { name: 'get_messages' },
  });
  check(res, {
    'get_messages status 200': (r) => r.status === 200,
  });
  return res;
}

function sendMessage(token, conversationId) {
  const content = `${MESSAGE_PREFIX} ${Date.now()} vu=${__VU} iter=${__ITER}`;
  const res = http.post(
    `${BASE_URL}/api/chat/${conversationId}/messages`,
    JSON.stringify({ content: content }),
    { headers: jsonHeaders(token), tags: { name: 'send_message' } }
  );
  check(res, {
    'send_message status 200': (r) => r.status === 200,
  });
  return res;
}

export function chatFlow(data) {
  getRecentConversations(data.token);
  getMessages(data.token, data.conversationId);
  if (SEND_MESSAGES) {
    sendMessage(data.token, data.conversationId);
  }
  sleep(SLEEP_SECONDS);
}

export function authFlow() {
  requireCredentials();
  const res = login(USERNAME, PASSWORD);
  check(res, {
    'login status 200': (r) => r.status === 200,
    'login returns token': (r) => {
      const body = parseJson(r);
      return body !== null && body.dt != null && !!body.dt.token;
    },
  });
  sleep(SLEEP_SECONDS);
}
