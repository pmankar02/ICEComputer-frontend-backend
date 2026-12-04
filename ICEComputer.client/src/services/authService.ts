import { API_BASE_URL } from "../config/apiConfig";

export interface SendOtpResponse {
  message: string;
  expiresInSeconds?: number;
  resendCooldownSeconds?: number;
  retryAfterSeconds?: number;
}

export interface VerifyOtpResponse {
  message: string;
  resetToken: string;
  expiresInSeconds: number;
}

export interface ResetPasswordResponse {
  message: string;
}

async function parseApiResponse<T>(
  response: Response,
  fallbackError: string
): Promise<T> {
  const rawText = await response.text();
  let data: Record<string, unknown> = {};

  if (rawText) {
    try {
      data = JSON.parse(rawText);
    } catch {
      throw new Error(
        response.ok
          ? "Unexpected response from server."
          : `Server error (${response.status}). Please try again.`
      );
    }
  }

  if (!response.ok) {
    const message =
      typeof data.message === "string" && data.message
        ? data.message
        : fallbackError;
    const error = new Error(message) as Error & {
      retryAfterSeconds?: number;
      status?: number;
    };
    error.status = response.status;
    if (typeof data.retryAfterSeconds === "number") {
      error.retryAfterSeconds = data.retryAfterSeconds;
    }
    throw error;
  }

  return data as T;
}

export async function sendPasswordResetOtp(
  mobile: string
): Promise<SendOtpResponse> {
  const response = await fetch(
    `${API_BASE_URL}/api/Auth/forgot-password/send-otp`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ mobile: mobile.trim() }),
    }
  );

  return parseApiResponse<SendOtpResponse>(
    response,
    "Unable to send OTP. Please try again."
  );
}

export async function verifyPasswordResetOtp(
  mobile: string,
  otp: string
): Promise<VerifyOtpResponse> {
  const response = await fetch(
    `${API_BASE_URL}/api/Auth/forgot-password/verify-otp`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        mobile: mobile.trim(),
        otp: otp.trim(),
      }),
    }
  );

  return parseApiResponse<VerifyOtpResponse>(
    response,
    "Invalid or expired OTP."
  );
}

export async function resetPasswordWithOtp(
  mobile: string,
  resetToken: string,
  newPassword: string,
  confirmPassword: string
): Promise<ResetPasswordResponse> {
  const response = await fetch(
    `${API_BASE_URL}/api/Auth/forgot-password/reset-password`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        mobile: mobile.trim(),
        resetToken,
        newPassword,
        confirmPassword,
      }),
    }
  );

  return parseApiResponse<ResetPasswordResponse>(
    response,
    "Unable to reset password. Please try again."
  );
}
