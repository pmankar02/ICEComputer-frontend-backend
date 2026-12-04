import { useEffect, useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import "./Login.css";
import { resetPasswordWithOtp } from "../services/authService";

interface ResetLocationState {
  mobile?: string;
  resetToken?: string;
}

function ResetPassword() {
  const navigate = useNavigate();
  const location = useLocation();
  const state = (location.state as ResetLocationState | null) ?? null;

  const mobile = state?.mobile ?? "";
  const resetToken = state?.resetToken ?? "";

  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [showNewPassword, setShowNewPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [successMessage, setSuccessMessage] = useState("");

  useEffect(() => {
    if (!mobile || !resetToken) {
      navigate("/forgot-password", { replace: true });
    }
  }, [mobile, resetToken, navigate]);

  const hasMinLength = newPassword.length >= 8;
  const hasUppercase = /[A-Z]/.test(newPassword);
  const hasLowercase = /[a-z]/.test(newPassword);
  const hasDigit = /\d/.test(newPassword);
  const isStrongPassword =
    hasMinLength && hasUppercase && hasLowercase && hasDigit;

  const handleResetPassword = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setError("");
    setSuccessMessage("");

    if (!newPassword || !confirmPassword) {
      setError("New password and confirm password are required.");
      return;
    }

    if (!isStrongPassword) {
      setError(
        "Password must be at least 8 characters and include uppercase, lowercase, and a number."
      );
      return;
    }

    if (newPassword !== confirmPassword) {
      setError("New password and confirm password do not match.");
      return;
    }

    try {
      setLoading(true);
      await resetPasswordWithOtp(
        mobile,
        resetToken,
        newPassword,
        confirmPassword
      );

      setSuccessMessage(
        "Password reset successfully. Redirecting to login..."
      );

      window.setTimeout(() => {
        navigate("/login", { replace: true });
      }, 1500);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Unable to reset password."
      );
    } finally {
      setLoading(false);
    }
  };

  if (!mobile || !resetToken) {
    return null;
  }

  return (
    <main className="login-page">
      <section className="login-brand">
        <div className="brand-icon">
          <i className="bi bi-shield-lock-fill"></i>
        </div>

        <h1>
          <span>ICE</span> Computer
        </h1>
        <p>Institute &amp; Online Service Management System</p>
      </section>

      <section className="login-card">
        <h2>Reset Password</h2>
        <p className="login-subtitle">
          Create a strong new password for +91 {mobile}.
        </p>

        {error && <div className="login-error">{error}</div>}
        {successMessage && <div className="login-success">{successMessage}</div>}

        <form onSubmit={handleResetPassword}>
          <label htmlFor="new-password">New Password</label>
          <div className="password-wrapper">
            <input
              id="new-password"
              type={showNewPassword ? "text" : "password"}
              className="form-control"
              placeholder="Enter new password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              autoComplete="new-password"
              disabled={Boolean(successMessage)}
              required
            />
            <button
              type="button"
              className="password-toggle"
              onClick={() => setShowNewPassword(!showNewPassword)}
              aria-label={showNewPassword ? "Hide password" : "Show password"}
            >
              <i
                className={`bi ${showNewPassword ? "bi-eye-slash" : "bi-eye"}`}
              ></i>
            </button>
          </div>

          <ul className="password-rules">
            <li className={hasMinLength ? "valid" : ""}>
              At least 8 characters
            </li>
            <li className={hasUppercase ? "valid" : ""}>
              One uppercase letter (A-Z)
            </li>
            <li className={hasLowercase ? "valid" : ""}>
              One lowercase letter (a-z)
            </li>
            <li className={hasDigit ? "valid" : ""}>One number (0-9)</li>
          </ul>

          <label htmlFor="confirm-password" className="password-label">
            Confirm Password
          </label>
          <div className="password-wrapper">
            <input
              id="confirm-password"
              type={showConfirmPassword ? "text" : "password"}
              className="form-control"
              placeholder="Confirm new password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              autoComplete="new-password"
              disabled={Boolean(successMessage)}
              required
            />
            <button
              type="button"
              className="password-toggle"
              onClick={() => setShowConfirmPassword(!showConfirmPassword)}
              aria-label={
                showConfirmPassword ? "Hide password" : "Show password"
              }
            >
              <i
                className={`bi ${
                  showConfirmPassword ? "bi-eye-slash" : "bi-eye"
                }`}
              ></i>
            </button>
          </div>

          <button
            type="submit"
            className="btn btn-primary login-button auth-action-button"
            disabled={loading || Boolean(successMessage)}
          >
            {loading ? "Resetting Password..." : "Reset Password"}
            {!loading && <i className="bi bi-check-circle"></i>}
          </button>
        </form>

        <p className="login-footer">
          Return to{" "}
          <Link to="/login" className="auth-back-link">
            Sign In
          </Link>
        </p>
      </section>

      <p className="login-copyright">
        © {new Date().getFullYear()} ICE Computer. All rights reserved.
      </p>
    </main>
  );
}

export default ResetPassword;
