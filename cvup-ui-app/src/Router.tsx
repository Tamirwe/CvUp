import { lazy, Suspense } from "react";
import { Navigate, Outlet, Route, Routes } from "react-router-dom";
import { NotFound } from "./pages/NotFound";
import { LayoutNotAuth } from "./layouts/LayoutNotAuth";
import { Login } from "./pages/authentication/Login";
import { Register } from "./pages/authentication/Register";
import { ForgotPassword } from "./pages/authentication/ForgotPassword";
import { PrivacyPolicy } from "./pages/legal/PrivacyPolicy";
import { TermsOfService } from "./pages/legal/TermsOfService";
import { PasswordReset } from "./pages/authentication/PasswordReset";
import { useStore } from "./Hooks/useStore";
import { CompleteRegistration } from "./pages/authentication/CompleteRegistration";

// The authenticated pages pull in the heavy leaves -- the pdf viewer, the rich
// text editor, the charts -- none of which the login screen has any use for.
// Loading them on demand keeps them off the initial page load.
//
// CvsDashboardLayout matters most: it eagerly imports about twenty dialogs,
// among them InterviewFullDialog (the pdf viewer) and the email senders (the
// quill editor), so lazy pages alone would not have deferred either.
const CvsDashboardLayout = lazy(() =>
  import("./layouts/CvsDashboardLayout").then((m) => ({
    default: m.CvsDashboardLayout,
  }))
);
const Home = lazy(() =>
  import("./pages/Home").then((m) => ({ default: m.Home }))
);
const Dashboard = lazy(() =>
  import("./pages/Dashboard").then((m) => ({ default: m.Dashboard }))
);
const CvPage = lazy(() =>
  import("./pages/CvPage").then((m) => ({ default: m.CvPage }))
);
const Position = lazy(() =>
  import("./pages/Position").then((m) => ({ default: m.Position }))
);
const CandidatesReport = lazy(() =>
  import("./pages/CandidatesReport").then((m) => ({
    default: m.CandidatesReport,
  }))
);
// Dev server only: the condition is false in a build, so the page is left out of it
const DbAdmin = import.meta.env.DEV
  ? lazy(() => import("./pages/DbAdmin").then((m) => ({ default: m.DbAdmin })))
  : null;

const AuthRoutes = () => {
  const rootStore = useStore();
  const { authStore } = rootStore;

  return authStore.isLoggedIn ? <Outlet /> : <Navigate to="/login" />;
};

// The layout must stay visible while a page chunk loads. If the root Suspense
// handles it, the whole layout is hidden, which cancels the closing transition of
// an open menu and leaves its invisible backdrop blocking the page.
const PageSuspense = () => (
  <Suspense fallback={<div></div>}>
    <Outlet />
  </Suspense>
);

const Router = () => {
  return (
    <Suspense fallback={<div></div>}>
      <Routes>
        <Route element={<AuthRoutes />}>
          <Route element={<CvsDashboardLayout />}>
            <Route element={<PageSuspense />}>
              <Route path="/" element={<Home />} />
              <Route path="/cv" element={<CvPage />} />
              <Route path="/position/:pid" element={<Position />} />
              <Route path="/dashboard" element={<Dashboard />} />
              <Route path="/candidatesreport" element={<CandidatesReport />} />
              {DbAdmin && <Route path="/dbadmin" element={<DbAdmin />} />}
            </Route>
          </Route>
        </Route>
        <Route element={<LayoutNotAuth />}>
          <Route path="/" element={<Login />} />
          <Route path="/login" element={<Login />} />
          <Route path="/register" element={<Register />} />
          <Route
            path="/complete-registration"
            element={<CompleteRegistration />}
          />
          <Route path="/forgot-password" element={<ForgotPassword />} />
          <Route path="/password-reset" element={<PasswordReset />} />
          {/* Public with or without a login: Google's OAuth consent screen links to them */}
          <Route path="/terms" element={<TermsOfService />} />
          <Route path="/privacy" element={<PrivacyPolicy />} />
        </Route>
        <Route path="*" element={<NotFound />} />
      </Routes>
    </Suspense>
  );
};

export default Router;
