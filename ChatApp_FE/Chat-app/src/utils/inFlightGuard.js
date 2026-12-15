export const createInFlightGuard = () => {
    const active = new Set();

    return {
        isActive: (key) => active.has(key),

        async run(key, task) {
            if (active.has(key)) {
                return { skipped: true, value: undefined };
            }

            active.add(key);
            try {
                return { skipped: false, value: await task() };
            } finally {
                active.delete(key);
            }
        }
    };
};
