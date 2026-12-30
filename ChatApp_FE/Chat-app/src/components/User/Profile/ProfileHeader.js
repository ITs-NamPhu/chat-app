import React from 'react';
import { FiArrowLeft } from 'react-icons/fi';

const ProfileHeader = ({ onBack }) => {
    return (
        <header className="profile-header">
            <button
                type="button"
                className="profile-back-btn"
                onClick={onBack}
                aria-label="Quay lại"
                title="Quay lại"
            >
                <FiArrowLeft aria-hidden="true" />
            </button>
            <h1>User Profile</h1>
        </header>
    );
};

export default ProfileHeader;
