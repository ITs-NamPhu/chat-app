import React from 'react';
import { FiAlertCircle, FiCamera } from 'react-icons/fi';
import { TbLoaderQuarter } from 'react-icons/tb';
import AuthImage from '../../Common/AuthImage';

const AvatarCard = ({
    avatarSrc,
    fullName,
    uploading,
    avatarError,
    fileInputRef,
    onPickAvatar,
    onAvatarChange
}) => {
    return (
        <section className="profile-card profile-card--image" aria-labelledby="profile-picture-heading">
            <h2 id="profile-picture-heading">Profile picture</h2>

            <div className="profile-avatar-wrap">
                <AuthImage
                    className="profile-avatar"
                    src={avatarSrc}
                    alt={fullName ? `Ảnh đại diện của ${fullName}` : 'Ảnh đại diện'}
                />

                {uploading && (
                    <span className="profile-avatar-uploading" role="status" aria-live="polite">
                        <TbLoaderQuarter className="profile-spin" aria-hidden="true" />
                        Đang tải...
                    </span>
                )}

                <button
                    type="button"
                    className="profile-camera-btn"
                    onClick={onPickAvatar}
                    disabled={uploading}
                    aria-label="Đổi ảnh đại diện"
                    title="Đổi ảnh đại diện"
                >
                    <FiCamera aria-hidden="true" />
                </button>
            </div>

            <button
                type="button"
                className="profile-change-photo"
                onClick={onPickAvatar}
                disabled={uploading}
            >
                Change photo
            </button>

            <p className="profile-avatar-hint">JPG, PNG, GIF, WEBP · tối đa 5MB</p>

            {avatarError && (
                <p className="profile-avatar-error" role="alert">
                    <FiAlertCircle aria-hidden="true" />
                    <span>{avatarError}</span>
                </p>
            )}

            <input
                ref={fileInputRef}
                id="profile-image-input"
                className="profile-file-input"
                type="file"
                accept="image/jpeg,image/png,image/gif,image/webp"
                onChange={onAvatarChange}
                tabIndex={-1}
                aria-hidden="true"
            />
        </section>
    );
};

export default AvatarCard;
