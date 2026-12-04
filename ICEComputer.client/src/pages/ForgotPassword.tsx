import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import "./Login.css";
import {
  sendPasswordResetOtp,
  verifyPasswordResetOtp,
} from "../services/authService";

type Step = "mobile" | "otp";

function formatTimer(totalSeconds: number): string {
  const mins = Math.floor(totalSeconds / 60);
  const secs = totalSeconds % 60;
  return `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
}

function ForgotPassword() {
  const navigate = useNavigate();

  const [step, setStep] = useState<Step>("mobile");
  const [mobile, setMobile] = useState("");
  const [otp, setOtp] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [infoMessage, setInfoMessage] = useState("");
  const [otpExpiresIn, setOtpExpiresIn] = useState(0);
  const [resendCooldown, setResendCooldown] = useState(0);

  useEffect(() => {
    if (otpExpiresIn <= 0 && resendCooldown <= 0) {
      return;
    }

    const timer = window.setInterval(() => {
      setOtpExpiresIn((prev) => (prev > 0 ? prev - 1 : 0));
      setResendCooldown((prev) => (prev > 0 ? prev - 1 : 0));
    }, 1000);

    return () => window.clearInterval(timer);
  }, [otpExpiresIn, resendCooldown]);

  const handleSendOtp = async (e?: FormEvent<HTMLFormElement>) => {
    if (e) {
      e.preventDefault();
    }
    setError("");
    setInfoMessage("");

    if (!/^[0-9]{10}$/.test(mobile.trim())) {
      setError("Please enter a valid 10-digit registered mobile number.");
      return;
    }

    try {
      setLoading(true);
      const res = await sendPasswordResetOtp(mobile);

      setStep("otp");
      setOtp("");
      setOtpExpiresIn(res.expiresInSeconds ?? 300);
      setResendCooldown(res.resendCooldownSeconds ?? 60);
      setInfoMessage(res.message);
    } catch (err) {
      const typedErr = err as Error & { retryAfterSeconds?: number };
      if (typeof typedErr.retryAfterSeconds === "number") {
        setResendCooldown(typedErr.retryAfterSeconds);
      }
      setError(typedErr.message || "Unable to send OTP.");
    } finally {
      setLoading(false);
    }
  };

  const handleVerifyOtp = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setError("");
    setInfoMessage("");

    if (!/^[0-9]{6}$/.test(otp.trim())) {
      setError("Please enter the 6-digit OTP sent to your mobile.");
      return;
    }

    if (otpExpiresIn <= 0) {
      setError("OTP has expired. Please request a new OTP.");
      return;
    }

    try {
      setLoading(true);
      const res = await verifyPasswordResetOtp(mobile, otp);

      navigate("/reset-password", {
        replace: true,
        state: {
          mobile: mobile.trim(),
          resetToken: res.resetToken,
        },
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Invalid or expired OTP.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <main className="login-page">
      <section className="login-brand">
        <div className="brand-icon">
          <i className="bi bi-mortarboard-fill"></i>
        </div>

        <h1>
          <span>ICE</span> Computer
        </h1>
        <p>Institute &amp; Online Service Management System</p>
      </section>

      <section className="login-card">
        <h2>{step === "mobile" ? "Forgot Password?" : "Verify OTP"}</h2>
        <p className="login-subtitle">
          {step === "mobile"
            ? "Enter your registered 10-digit mobile number to receive an SMS OTP."
            : `Enter the 6-digit OTP sent to +91 ${mobile}.`}
        </p>

        {error && <div className="login-error">{error}</div>}
        {infoMessage && <div className="login-info">{infoMessage}</div>}

        {step === "mobile" ? (
          <form onSubmit={handleSendOtp}>
            <label htmlFor="forgot-mobile">Registered Mobile Number</label>
            <input
              id="forgot-mobile"
              type="tel"
              className="form-control"
              placeholder="Enter 10-digit mobile number"
              value={mobile}
              onChange={(e) =>
                setMobile(e.target.value.replace(/\D/g, "").slice(0, 10))
              }
              autoComplete="tel-national"
              maxLength={10}
              required
            />

            <button
              type="submit"
              className="btn btn-primary login-button auth-action-button"
              disabled={loading}
            >
              {loading ? "Sending OTP..." : "Send OTP"}
              {!loading && <i className="bi bi-send"></i>}
            </button>
          </form>
        ) : (
          <form onSubmit={handleVerifyOtp}>
            <div className="otp-status-bar">
              <span>
                {otpExpiresIn > 0
                  ? `Expires in ${formatTimer(otpExpiresIn)}`
                  : "OTP expired"}
              </span>
              <button
                type="button"
                className="forgot-link"
                onClick={() => {
                  setStep("mobile");
                  setOtp("");
                  setError("");
                  setInfoMessage("");
                }}
              >
                Change number
              </button>
            </div>

            <label htmlFor="otp-code">6-Digit OTP</label>
            <input
              id="otp-code"
              type="text"
              inputMode="numeric"
              className="form-control otp-input"
              placeholder="Enter 6-digit OTP"
              value={otp}
              onChange={(e) =>
                setOtp(e.target.value.replace(/\D/g, "").slice(0, 6))
              }
              autoComplete="one-time-code"
              maxLength={6}
              required
            />

            <button
              type="submit"
              className="btn btn-primary login-button auth-action-button"
              disabled={loading || otpExpiresIn <= 0}
            >
              {loading ? "Verifying..." : "Verify OTP"}
              {!loading && <i className="bi bi-shield-check"></i>}
            </button>

            <div className="resend-row">
              {resendCooldown > 0 ? (
                <span className="resend-timer">
                  Resend OTP available in {resendCooldown}s
                </span>
              ) : (
                <button
                  type="button"
                  className="forgot-link"
                  onClick={() => void handleSendOtp()}
                  disabled={loading}
                >
                  Resend OTP
                </button>
              )}
            </div>
          </form>
        )}

        <p className="login-footer">
          Remember your password?{" "}
          <Link to="/login" className="auth-back-link">
            Back to Sign In
          </Link>
        </p>
      </section>

      <p className="login-copyright">
        © {new Date().getFullYear()} ICE Computer. All rights reserved.
      </p>
    </main>
  );
}

export default ForgotPassword;
