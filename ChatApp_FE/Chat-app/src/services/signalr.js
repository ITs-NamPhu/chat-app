import {
    HubConnectionBuilder,
    HubConnectionState,
    LogLevel
} from '@microsoft/signalr';

import { receiveMessage, upsertConversation } from '../redux/action/chatAction';
import { store } from '../redux/store';
import { getConversationSummary } from './apiCall';
import { toConversationVM, toMessageVM } from '../utils/chatMapper';

const DEFAULT_API_BASE_URL = 'http://localhost:5002';
const retryDelays = [1000, 2000, 5000, 10000, 30000];

let connection = null;
let startPromise = null;
let retryTimer = null;
let retryAttempt = 0;
let stopped = false;

const pendingEnrich = new Set();

const enrichConversation = (conversationId) => {
    if (conversationId == null || pendingEnrich.has(conversationId)) {
        return;
    }

    pendingEnrich.add(conversationId);

    getConversationSummary(conversationId)
        .then((res) => {
            if (!store.getState().user.isAuthentication) {
                return;
            }

            if (res?.ec === 0 && res.dt && res.dt.id != null) {
                store.dispatch(upsertConversation({
                    conversation: toConversationVM(res.dt)
                }));
            }
        })
        .catch(() => undefined)
        .finally(() => {
            pendingEnrich.delete(conversationId);
        });
};

const apiBaseUrl = () => {
    const env = import.meta.env;
    const configured = env && env.VITE_API_URL ? env.VITE_API_URL : DEFAULT_API_BASE_URL;
    return String(configured).replace(/\/+$/, '');
};

const hubUrl = () => `${apiBaseUrl()}/hubs/chat`;

const handleReceiveMessage = (dto) => {
    if (!dto || dto.id == null || dto.conversationId == null) {
        return;
    }

    const account = store.getState().user.account;
    const message = toMessageVM(dto, account.userId);
    const known = store.getState().chat.conversations.some(
        (conversation) => conversation.id === dto.conversationId
    );

    store.dispatch(receiveMessage({ message }));

    if (!known) {
        enrichConversation(dto.conversationId);
    }
};

function scheduleRetry() {
    if (stopped || retryTimer) {
        return;
    }

    const delay = retryDelays[Math.min(retryAttempt, retryDelays.length - 1)];
    retryAttempt += 1;

    retryTimer = setTimeout(() => {
        retryTimer = null;
        void startSignalR();
    }, delay);
}

function createConnection() {
    const connection = new HubConnectionBuilder()
        .withUrl(hubUrl(), {
            accessTokenFactory: () => store.getState().user.account.access_token || '',
            withCredentials: false
        })
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(LogLevel.Warning)
        .build();

    connection.on('ReceiveMessage', handleReceiveMessage);
    connection.onclose(() => scheduleRetry());
    connection.onreconnected(() => {
        retryAttempt = 0;
    });

    return connection;
}

export const startSignalR = async () => {
    stopped = false;

    if (!connection) {
        connection = createConnection();
    }

    const active = connection;

    if (
        active.state === HubConnectionState.Connected ||
        active.state === HubConnectionState.Connecting ||
        active.state === HubConnectionState.Reconnecting
    ) {
        return startPromise;
    }

    if (startPromise) {
        return startPromise;
    }

    startPromise = active.start()
        .then(() => {
            if (connection !== active) {
                return;
            }

            retryAttempt = 0;
            startPromise = null;
        })
        .catch(() => {
            if (connection !== active) {
                return;
            }

            startPromise = null;
            scheduleRetry();
        });

    return startPromise;
};

export const stopSignalR = async () => {
    stopped = true;
    pendingEnrich.clear();

    if (retryTimer) {
        clearTimeout(retryTimer);
        retryTimer = null;
    }

    retryAttempt = 0;
    startPromise = null;

    const active = connection;
    connection = null;

    if (!active) {
        return;
    }

    active.off('ReceiveMessage', handleReceiveMessage);
    await active.stop().catch(() => undefined);
};
