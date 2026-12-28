// Bảng extension hỗ trợ -> Content-Type chuẩn gửi BE và dùng khi PUT lên storage.
// BE (MediaValidationRules) dùng đúng bảng Content-Type này để suy ra extension lưu trữ.
const EXTENSION_CONTENT_TYPES = {
    // Ảnh
    '.jpg': 'image/jpeg',
    '.jpeg': 'image/jpeg',
    '.png': 'image/png',
    '.gif': 'image/gif',
    '.webp': 'image/webp',
    // Video
    '.mp4': 'video/mp4',
    '.webm': 'video/webm',
    '.mov': 'video/quicktime',
    // Tài liệu
    '.pdf': 'application/pdf',
    '.doc': 'application/msword',
    '.docx': 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    '.xls': 'application/vnd.ms-excel',
    '.xlsx': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    '.ppt': 'application/vnd.ms-powerpoint',
    '.pptx': 'application/vnd.openxmlformats-officedocument.presentationml.presentation',
    '.csv': 'text/csv',
    '.txt': 'text/plain',
    '.md': 'text/markdown',
    // Code / cấu hình
    '.html': 'text/html',
    '.htm': 'text/html',
    '.css': 'text/css',
    '.scss': 'text/x-scss',
    '.js': 'text/javascript',
    '.mjs': 'text/javascript',
    '.cjs': 'text/javascript',
    '.jsx': 'text/jsx',
    '.ts': 'text/x-typescript',
    '.tsx': 'text/x-tsx',
    '.json': 'application/json',
    '.xml': 'application/xml',
    '.yaml': 'application/yaml',
    '.yml': 'application/yaml',
    '.cs': 'text/x-csharp',
    '.java': 'text/x-java-source',
    '.py': 'text/x-python',
    '.c': 'text/x-c',
    '.h': 'text/x-h',
    '.cpp': 'text/x-cpp',
    '.hpp': 'text/x-hpp',
    '.go': 'text/x-go',
    '.rs': 'text/x-rust',
    '.kt': 'text/x-kotlin',
    '.swift': 'text/x-swift',
    '.php': 'text/x-php',
    '.rb': 'text/x-ruby',
    '.vue': 'text/x-vue',
    '.svelte': 'text/x-svelte',
    '.sql': 'application/sql',
    '.sh': 'application/x-sh',
    '.bat': 'application/x-bat',
    '.ps1': 'text/x-powershell'
};

export const ACCEPTED_UPLOAD_EXTENSIONS = Object.keys(EXTENSION_CONTENT_TYPES).join(',');

const extensionOf = (fileName) => {
    const name = String(fileName ?? '').trim().toLowerCase();
    const dotIndex = name.lastIndexOf('.');
    return dotIndex > 0 ? name.slice(dotIndex) : '';
};

// Ưu tiên map theo extension vì nhiều trình duyệt để trống file.type với file code/tài liệu.
export const resolveContentType = (file) => {
    const byExtension = EXTENSION_CONTENT_TYPES[extensionOf(file?.name)];
    if (byExtension) return byExtension;
    return String(file?.type ?? '').trim().toLowerCase();
};

// Map content type của file sang MediaType mà BE chấp nhận (Image/Video/File).
export const resolveMediaType = (contentType) => {
    const normalized = String(contentType ?? '').trim().toLowerCase();
    if (!normalized) return null;
    if (normalized.startsWith('image/')) return 'Image';
    if (normalized.startsWith('video/')) return 'Video';
    return 'File';
};

// Upload trực tiếp file lên presigned URL (S3/MinIO) bằng PUT, không qua axios instance
// để tránh gắn Bearer token của app vào request storage.
export const uploadFileToPresignedUrl = async (uploadUrl, file, contentType, fetchImpl = fetch) => {
    const headers = { 'Content-Type': contentType || file.type };
    const response = await fetchImpl(uploadUrl, {
        method: 'PUT',
        headers,
        body: file
    });

    if (!response || !response.ok) {
        throw new Error('Không thể tải file lên kho lưu trữ.');
    }

    return true;
};
