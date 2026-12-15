import { FETCH_MESSAGES_SUCCESS, FETCH_RECENT_SUCCESS, RECEIVE_MESSAGE, SELECT_CONVERSATION, SEND_MESSAGE_SUCCESS, UPSERT_CONVERSATION } from '../action/chatAction.js';
import chatReducer, { initialChatState } from '../reducer/chatReducer.js';

const run = async (name, fn) => {
    try {
        await fn();
        console.log(`ok - ${name}`);
    } catch (error) {
        console.error(`not ok - ${name}`);
        console.error(error);
        process.exitCode = 1;
    }
};

const assert = (condition, message) => {
    if (!condition) {
        throw new Error(message);
    }
};

const deepEqual = (actual, expected) => JSON.stringify(actual) === JSON.stringify(expected);

await run('fetchRecentSuccess appends older conversations and stores cursor', () => {
    const first = chatReducer(
        initialChatState,
        {
            type: FETCH_RECENT_SUCCESS,
            payload: {
                items: [{ id: 1, updateAt: '2026-01-02T00:00:00Z' }],
                meta: { nextCursorUpdatedAt: 'a', nextCursorConversationId: 1, hasMore: true }
            }
        }
    );
    const second = chatReducer(first, {
        type: FETCH_RECENT_SUCCESS,
        payload: {
            append: true,
            items: [{ id: 2, updateAt: '2026-01-01T00:00:00Z' }],
            meta: { nextCursorUpdatedAt: 'b', nextCursorConversationId: 2, hasMore: false }
        }
    });

    assert(deepEqual(second.conversations.map((item) => item.id), [1, 2]), 'conversation ids mismatch');
    assert(second.recentCursor.hasMore === false, 'hasMore should be false');
    assert(second.recentCursor.nextCursorConversationId === 2, 'cursor id mismatch');
});

await run('fetchMessagesSuccess prepends older page and stores message cursor', () => {
    const state = {
        ...initialChatState,
        messagesByConversation: {
            10: {
                items: [{ id: 3, content: 'new' }],
                cursor: { nextCursorCreatedAt: 'c1', nextCursorMessageId: 3 },
                hasMore: true,
                loaded: true
            }
        }
    };

    const next = chatReducer(state, {
        type: FETCH_MESSAGES_SUCCESS,
        payload: {
            conversationId: 10,
            items: [{ id: 1, content: 'old' }, { id: 2, content: 'mid' }],
            meta: { nextCursorCreatedAt: 'c2', nextCursorMessageId: 1, hasMore: false }
        }
    });

    assert(deepEqual(next.messagesByConversation[10].items.map((m) => m.id), [1, 2, 3]), 'messages not prepended');
    assert(next.messagesByConversation[10].cursor.nextCursorMessageId === 1, 'message cursor mismatch');
    assert(next.messagesByConversation[10].hasMore === false, 'message hasMore mismatch');
});

await run('fetchMessagesSuccess replace sets around window and newer cursor', () => {
    const state = {
        ...initialChatState,
        messagesByConversation: {
            10: {
                items: [{ id: 100, content: 'latest' }],
                cursor: { nextCursorCreatedAt: 'old', nextCursorMessageId: 100 },
                hasMore: true,
                loaded: true
            }
        }
    };

    const next = chatReducer(state, {
        type: FETCH_MESSAGES_SUCCESS,
        payload: {
            conversationId: 10,
            replace: true,
            items: [{ id: 5, content: 'a' }, { id: 6, content: 'b' }],
            meta: {
                nextCursorCreatedAt: 'older',
                nextCursorMessageId: 5,
                hasMore: true,
                nextCursorCreatedAtNewer: 'newer',
                nextCursorMessageIdNewer: 6,
                hasMoreNewer: true
            }
        }
    });

    assert(deepEqual(next.messagesByConversation[10].items.map((m) => m.id), [5, 6]), 'replace did not set window');
    assert(next.messagesByConversation[10].hasMore === true, 'older hasMore mismatch');
    assert(next.messagesByConversation[10].hasMoreNewer === true, 'newer hasMore mismatch');
    assert(next.messagesByConversation[10].cursor.nextCursorMessageIdNewer === 6, 'newer cursor mismatch');
});

console.log('chatReducer search/around checks done');
