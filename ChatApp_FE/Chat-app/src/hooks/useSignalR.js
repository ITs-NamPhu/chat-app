import { useEffect } from 'react';
import { useSelector } from 'react-redux';

import { startSignalR, stopSignalR } from '../services/signalr';

const useSignalR = () => {
    const isAuthentication = useSelector((state) => state.user.isAuthentication);
    const userId = useSelector((state) => state.user.account.userId);

    useEffect(() => {
        if (!isAuthentication || !userId) {
            return undefined;
        }

        void startSignalR();

        return () => {
            void stopSignalR();
        };
    }, [isAuthentication, userId]);
};

export default useSignalR;
