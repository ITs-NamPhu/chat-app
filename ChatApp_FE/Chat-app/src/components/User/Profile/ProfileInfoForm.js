import React from 'react';
import {
    FiAlertCircle,
    FiAtSign,
    FiCheckCircle,
    FiMail,
    FiRefreshCw,
    FiUser
} from 'react-icons/fi';
import { TbLoaderQuarter } from 'react-icons/tb';

const FIELDS = [
    {
        name: 'username',
        id: 'profile-username',
        label: 'Username',
        type: 'text',
        placeholder: 'Enter your username',
        autoComplete: 'username',
        maxLength: 50,
        icon: FiAtSign
    },
    {
        name: 'fullName',
        id: 'profile-fullname',
        label: 'Full name',
        type: 'text',
        placeholder: 'Enter your full name',
        autoComplete: 'name',
        maxLength: 100,
        icon: FiUser
    },
    {
        name: 'email',
        id: 'profile-email',
        label: 'Email',
        type: 'email',
        placeholder: 'Enter your email',
        autoComplete: 'email',
        maxLength: 100,
        icon: FiMail
    }
];

const ProfileInfoForm = ({
    form,
    errors,
    status,
    loading,
    saving,
    loadError,
    isDirty,
    onChange,
    onSubmit,
    onCancel,
    onRetry
}) => {
    const disabled = loading || saving;

    return (
        <section className="profile-card profile-card--info" aria-labelledby="profile-info-heading">
            <h2 id="profile-info-heading">Personal information</h2>

            <form className="profile-form" onSubmit={onSubmit} noValidate>
                {loadError && (
                    <div className="profile-banner profile-banner--error" role="alert">
                        <FiAlertCircle aria-hidden="true" />
                        <span>{loadError}</span>
                        {onRetry && (
                            <button type="button" className="profile-retry-btn" onClick={onRetry}>
                                <FiRefreshCw aria-hidden="true" />
                                Thử lại
                            </button>
                        )}
                    </div>
                )}

                {loading && !loadError && (
                    <div className="profile-banner profile-banner--info" role="status">
                        <TbLoaderQuarter className="profile-spin" aria-hidden="true" />
                        <span>Đang tải thông tin...</span>
                    </div>
                )}

                <fieldset className="profile-fieldset" disabled={disabled}>
                    {FIELDS.map(({ name, id, label, type, placeholder, autoComplete, maxLength, icon: Icon }) => {
                        const error = errors[name];
                        const errorId = `${id}-error`;

                        return (
                            <div className="profile-field" key={name}>
                                <label htmlFor={id}>{label}</label>
                                <div className="profile-input-wrap">
                                    <span className="profile-input-icon" aria-hidden="true">
                                        <Icon />
                                    </span>
                                    <input
                                        id={id}
                                        name={name}
                                        type={type}
                                        value={form[name]}
                                        placeholder={placeholder}
                                        autoComplete={autoComplete}
                                        maxLength={maxLength}
                                        onChange={onChange}
                                        aria-invalid={error ? 'true' : undefined}
                                        aria-describedby={error ? errorId : undefined}
                                        required
                                    />
                                </div>
                                {error && (
                                    <p className="profile-field-error" id={errorId}>
                                        <FiAlertCircle aria-hidden="true" />
                                        <span>{error}</span>
                                    </p>
                                )}
                            </div>
                        );
                    })}
                </fieldset>

                {status && (
                    <div
                        className={`profile-banner profile-banner--${status.type}`}
                        role={status.type === 'error' ? 'alert' : 'status'}
                        aria-live="polite"
                    >
                        {status.type === 'error' ? (
                            <FiAlertCircle aria-hidden="true" />
                        ) : (
                            <FiCheckCircle aria-hidden="true" />
                        )}
                        <span>{status.text}</span>
                    </div>
                )}

                <div className="profile-actions">
                    <button
                        type="button"
                        className="profile-btn profile-btn--cancel"
                        onClick={onCancel}
                        disabled={disabled}
                    >
                        Cancel
                    </button>
                    <button
                        type="submit"
                        className="profile-btn profile-btn--save"
                        disabled={disabled || !isDirty}
                    >
                        {saving && <TbLoaderQuarter className="profile-spin" aria-hidden="true" />}
                        {saving ? 'Saving...' : 'Save changes'}
                    </button>
                </div>
            </form>
        </section>
    );
};

export default ProfileInfoForm;
