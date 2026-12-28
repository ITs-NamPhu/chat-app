import React, { useEffect, useState } from 'react';
import { resolveAvatarUrl, toBackendFilePath } from '../../utils/assetUrl';
import { fetchAuthImageUrl } from '../../utils/authImage';

const DEFAULT_AVATAR = '/images/default-user-avatar.png';

const AuthImage = ({
    src,
    alt = '',
    fallback = DEFAULT_AVATAR,
    onError,
    ...imgProps
}) => {
    const resolved = resolveAvatarUrl(src);
    const backendPath = toBackendFilePath(src);
    const needsAuth = backendPath.length > 0;
    const key = needsAuth ? backendPath : resolved;

    const [blobResult, setBlobResult] = useState({ path: '', url: '', failed: false });
    const [failedKey, setFailedKey] = useState('');

    useEffect(() => {
        if (!needsAuth) return;

        let cancelled = false;
        fetchAuthImageUrl(backendPath)
            .then((url) => {
                if (!cancelled) setBlobResult({ path: backendPath, url, failed: false });
            })
            .catch(() => {
                if (!cancelled) setBlobResult({ path: backendPath, url: '', failed: true });
            });

        return () => {
            cancelled = true;
        };
    }, [needsAuth, backendPath]);

    const currentBlob = blobResult.path === backendPath
        ? blobResult
        : { url: '', failed: false };
    const failed = failedKey === key
        || (needsAuth && currentBlob.failed)
        || !key;

    const finalSrc = failed
        ? resolveAvatarUrl(fallback)
        : needsAuth
            ? currentBlob.url
            : resolved;

    return (
        <img
            src={finalSrc || undefined}
            alt={alt}
            {...imgProps}
            onError={(event) => {
                setFailedKey(key);
                onError?.(event);
            }}
        />
    );
};

export default AuthImage;
