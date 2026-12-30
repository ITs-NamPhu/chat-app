import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import ProfileHeader from './ProfileHeader';
import AvatarCard from './AvatarCard';
import ProfileInfoForm from './ProfileInfoForm';
import {
    getUserProfile,
    updateUserAvatar,
    updateUserProfile
} from '../../../services/apiCall';
import { doUpdateProfile } from '../../../redux/action/userAction';
import './Profile.scss';

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const ALLOWED_AVATAR_EXTENSIONS = ['.jpg', '.jpeg', '.png', '.gif', '.webp'];
const MAX_AVATAR_SIZE = 5 * 1024 * 1024;

const EMPTY_FORM = { username: '', fullName: '', email: '' };

const validateProfile = (values) => {
    const errors = {};
    const username = values.username.trim();
    const fullName = values.fullName.trim();
    const email = values.email.trim();

    if (!username) {
        errors.username = 'Vui lòng nhập username.';
    } else if (username.length > 50) {
        errors.username = 'Username tối đa 50 ký tự.';
    }

    if (!fullName) {
        errors.fullName = 'Vui lòng nhập họ và tên.';
    } else if (fullName.length > 100) {
        errors.fullName = 'Họ và tên tối đa 100 ký tự.';
    }

    if (!email) {
        errors.email = 'Vui lòng nhập email.';
    } else if (!EMAIL_PATTERN.test(email)) {
        errors.email = 'Email không hợp lệ.';
    } else if (email.length > 100) {
        errors.email = 'Email tối đa 100 ký tự.';
    }

    return errors;
};

const validateAvatarFile = (file) => {
    const fileName = file?.name || '';
    const dotIndex = fileName.lastIndexOf('.');
    const extension = dotIndex >= 0 ? fileName.slice(dotIndex).toLowerCase() : '';

    if (!ALLOWED_AVATAR_EXTENSIONS.includes(extension)) {
        return 'Ảnh đại diện chỉ chấp nhận định dạng JPG, PNG, GIF hoặc WEBP.';
    }
    if (file.size > MAX_AVATAR_SIZE) {
        return 'Ảnh đại diện không được vượt quá 5MB.';
    }
    return '';
};

const Profile = () => {
    const dispatch = useDispatch();
    const navigate = useNavigate();
    const { userId, fullName, avatarUrl } = useSelector((state) => state.user.account);
    const fallbackNameRef = useRef(fullName || '');

    const [form, setForm] = useState({ ...EMPTY_FORM, fullName: fullName || '' });
    const [savedForm, setSavedForm] = useState({ ...EMPTY_FORM, fullName: fullName || '' });
    const [fieldErrors, setFieldErrors] = useState({});
    const [status, setStatus] = useState(null);
    const [loading, setLoading] = useState(Boolean(userId));
    const [loadError, setLoadError] = useState('');
    const [saving, setSaving] = useState(false);

    const [previewUrl, setPreviewUrl] = useState('');
    const [uploading, setUploading] = useState(false);
    const [avatarError, setAvatarError] = useState('');
    const fileInputRef = useRef(null);
    const previewUrlRef = useRef('');
    const formRef = useRef(null);

    const isDirty =
        form.username !== savedForm.username ||
        form.fullName !== savedForm.fullName ||
        form.email !== savedForm.email;

    const loadProfile = useCallback(async () => {
        if (!userId) {
            setLoading(false);
            setLoadError('Không tìm thấy thông tin tài khoản. Vui lòng đăng nhập lại.');
            return;
        }

        setLoading(true);
        setLoadError('');

        try {
            const res = await getUserProfile(userId);
            const data = res?.dt;

            if (res?.ec === 0 && data) {
                const nextForm = {
                    username: data.username ?? '',
                    fullName: data.fullName ?? fallbackNameRef.current,
                    email: data.email ?? ''
                };

                setForm(nextForm);
                setSavedForm(nextForm);
                setFieldErrors({});
                setStatus(null);

                if (data.fullName || data.avatarUrl) {
                    dispatch(doUpdateProfile({
                        dt: {
                            fullName: data.fullName,
                            avatarUrl: data.avatarUrl
                        }
                    }));
                }
            } else {
                setLoadError(res?.em || 'Không thể tải thông tin hồ sơ. Vui lòng thử lại.');
            }
        } catch (error) {
            setLoadError(error?.em || error?.message || 'Không thể tải thông tin hồ sơ. Vui lòng thử lại.');
        } finally {
            setLoading(false);
        }
    }, [dispatch, userId]);

    useEffect(() => {
        loadProfile();
    }, [loadProfile]);

    useEffect(() => {
        return () => {
            if (previewUrlRef.current) {
                URL.revokeObjectURL(previewUrlRef.current);
            }
        };
    }, []);

    const handleBack = () => {
        if (window.history.state?.idx > 0) {
            navigate(-1);
        } else {
            navigate('/chat');
        }
    };

    const handleFieldChange = (event) => {
        const { name, value } = event.target;

        setForm((prev) => ({ ...prev, [name]: value }));
        setStatus(null);
        setFieldErrors((prev) => {
            if (!prev[name]) return prev;
            const next = { ...prev };
            delete next[name];
            return next;
        });
    };

    const handleCancel = () => {
        setForm(savedForm);
        setFieldErrors({});
        setStatus(null);
    };

    const handleSubmit = async (event) => {
        event.preventDefault();
        setStatus(null);

        const errors = validateProfile(form);
        setFieldErrors(errors);

        const firstErrorField = Object.keys(errors)[0];
        if (firstErrorField) {
            const input = formRef.current?.querySelector(`[name="${firstErrorField}"]`);
            input?.focus();
            return;
        }

        if (!userId) {
            const message = 'Không tìm thấy thông tin tài khoản. Vui lòng đăng nhập lại.';
            setStatus({ type: 'error', text: message });
            toast.error(message);
            return;
        }

        const payload = {
            username: form.username.trim(),
            fullName: form.fullName.trim(),
            email: form.email.trim()
        };

        setSaving(true);

        try {
            const res = await updateUserProfile(userId, payload);

            if (res?.ec === 0) {
                const data = res.dt || {};
                const nextForm = {
                    username: data.username ?? payload.username,
                    fullName: data.fullName ?? payload.fullName,
                    email: data.email ?? payload.email
                };

                setForm(nextForm);
                setSavedForm(nextForm);
                dispatch(doUpdateProfile({
                    dt: {
                        fullName: nextForm.fullName,
                        avatarUrl: data.avatarUrl
                    }
                }));
                setStatus({
                    type: 'success',
                    text: `Đã lưu thông tin của ${nextForm.fullName}!`
                });
                toast.success('Cập nhật thông tin thành công.');
            } else {
                const message = res?.em || 'Không thể lưu thông tin. Vui lòng thử lại.';
                setStatus({ type: 'error', text: message });
                toast.error(message);
            }
        } catch (error) {
            const message = error?.em || error?.message || 'Không thể lưu thông tin. Vui lòng thử lại.';
            setStatus({ type: 'error', text: message });
            toast.error(message);
        } finally {
            setSaving(false);
        }
    };

    const clearPreview = () => {
        if (previewUrlRef.current) {
            URL.revokeObjectURL(previewUrlRef.current);
            previewUrlRef.current = '';
        }
        setPreviewUrl('');
    };

    const handlePickAvatar = () => {
        if (!uploading) {
            fileInputRef.current?.click();
        }
    };

    const handleAvatarChange = async (event) => {
        const file = event.target.files?.[0];
        event.target.value = '';
        if (!file) return;

        const validationError = validateAvatarFile(file);
        if (validationError) {
            setAvatarError(validationError);
            toast.error(validationError);
            return;
        }

        if (!userId) {
            const message = 'Không tìm thấy thông tin tài khoản. Vui lòng đăng nhập lại.';
            setAvatarError(message);
            toast.error(message);
            return;
        }

        setAvatarError('');
        const objectUrl = URL.createObjectURL(file);
        if (previewUrlRef.current) {
            URL.revokeObjectURL(previewUrlRef.current);
        }
        previewUrlRef.current = objectUrl;
        setPreviewUrl(objectUrl);
        setUploading(true);

        try {
            const res = await updateUserAvatar(userId, file);

            if (res?.ec === 0) {
                dispatch(doUpdateProfile({
                    dt: {
                        avatarUrl: res.dt?.avatarUrl,
                        fullName: res.dt?.fullName
                    }
                }));
                clearPreview();
                toast.success('Cập nhật ảnh đại diện thành công.');
            } else {
                const message = res?.em || 'Không thể cập nhật ảnh đại diện. Vui lòng thử lại.';
                clearPreview();
                setAvatarError(message);
                toast.error(message);
            }
        } catch (error) {
            const message = error?.em || error?.message || 'Không thể cập nhật ảnh đại diện. Vui lòng thử lại.';
            clearPreview();
            setAvatarError(message);
            toast.error(message);
        } finally {
            setUploading(false);
        }
    };

    return (
        <div className="profile-page">
            <ProfileHeader onBack={handleBack} />

            <main className="profile-container" ref={formRef}>
                <AvatarCard
                    avatarSrc={previewUrl || avatarUrl}
                    fullName={form.fullName || fullName}
                    uploading={uploading}
                    avatarError={avatarError}
                    fileInputRef={fileInputRef}
                    onPickAvatar={handlePickAvatar}
                    onAvatarChange={handleAvatarChange}
                />

                <ProfileInfoForm
                    form={form}
                    errors={fieldErrors}
                    status={status}
                    loading={loading}
                    saving={saving}
                    loadError={loadError}
                    isDirty={isDirty}
                    onChange={handleFieldChange}
                    onSubmit={handleSubmit}
                    onCancel={handleCancel}
                    onRetry={loadProfile}
                />
            </main>
        </div>
    );
};

export default Profile;
