const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function validateEmail(email) {
  if (!email || !email.trim()) {
    return 'Vui lòng nhập địa chỉ email.';
  }
  if (!EMAIL_REGEX.test(email.trim())) {
    return 'Định dạng email không hợp lệ.';
  }
  return '';
}

export function extractApiError(err, fallbackMessage) {
  const data = err?.response?.data;
  if (data?.message) return data.message;
  if (data?.errors) {
    const firstKey = Object.keys(data.errors)[0];
    if (firstKey && Array.isArray(data.errors[firstKey]) && data.errors[firstKey][0]) {
      return data.errors[firstKey][0];
    }
  }
  return fallbackMessage;
}
