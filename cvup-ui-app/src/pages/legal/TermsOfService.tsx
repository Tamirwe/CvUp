import { Link } from "react-router-dom";
import { LegalPage } from "../../components/public/LegalPage";
import { LEGAL_CONTACT_EMAIL } from "../../constants/LegalConsts";

export const TermsOfService = () => {
  return (
    <LegalPage title="Terms of Service">
      <p>
        These terms govern your use of CvUp, a recruiting and CV management application
        ("CvUp", "the service"). By creating an account or using CvUp you agree to these
        terms. If you use CvUp for an organization, you agree on its behalf.
      </p>

      <h2>1. The service</h2>
      <p>
        CvUp helps recruiters collect, store, search and organize CVs, manage candidates,
        positions and customers, and schedule interviews. Optional features include AI
        analysis of CVs and adding scheduled interviews to your Google Calendar.
      </p>

      <h2>2. Accounts</h2>
      <ul>
        <li>You must give accurate information when registering and keep it up to date.</li>
        <li>
          You are responsible for keeping your password secret and for all activity under your
          account. Tell us right away if you suspect unauthorized access.
        </li>
        <li>Accounts are for the people of your organization that you authorize to use them.</li>
      </ul>

      <h2>3. Your data</h2>
      <ul>
        <li>
          You keep all rights to the data you upload, including CVs and candidate, customer and
          contact information. You allow CvUp to process it only to provide the service to you.
        </li>
        <li>
          You are responsible for having the right to collect and use this data, including
          candidates' personal information, and for complying with the privacy and employment
          laws that apply to you.
        </li>
        <li>
          How CvUp handles personal information is described in the{" "}
          <Link to="/privacy">Privacy Policy</Link>.
        </li>
      </ul>

      <h2>4. Acceptable use</h2>
      <p>You agree not to:</p>
      <ul>
        <li>Use CvUp for anything unlawful, or to send spam or unsolicited messages.</li>
        <li>Upload content you have no right to use, or that contains malware.</li>
        <li>Try to access other organizations' data, or bypass the service's security.</li>
        <li>Overload, disrupt, copy or resell the service.</li>
      </ul>

      <h2>5. Third-party services</h2>
      <p>
        Some features use third-party services. Connecting Google Calendar is optional; when
        you connect, your use of Google is also subject to Google's terms, and you can
        disconnect at any time from the interview scheduling form or from your Google Account.
        CvUp is not responsible for third-party services.
      </p>

      <h2>6. AI features</h2>
      <p>
        AI analysis and suggestions may be incomplete or inaccurate. Review them before
        relying on them, and do not base hiring decisions on them alone.
      </p>

      <h2>7. Availability and changes</h2>
      <p>
        We work to keep CvUp available and secure, but we do not promise it will be
        uninterrupted or error free. We may change, add or remove features. We may update
        these terms; the date at the top shows the latest version, and continuing to use CvUp
        after a change means you accept it.
      </p>

      <h2>8. Suspension and termination</h2>
      <p>
        You can stop using CvUp at any time and ask us to delete your account. We may suspend
        or close an account that breaks these terms or puts the service or other users at
        risk.
      </p>

      <h2>9. Disclaimer and limitation of liability</h2>
      <p>
        CvUp is provided "as is" and "as available", without warranties of any kind, to the
        extent the law allows. To the extent the law allows, CvUp is not liable for indirect,
        incidental or consequential damages, or for lost data, profits or business, arising
        from use of the service.
      </p>

      <h2>10. Contact</h2>
      <p>
        Questions about these terms: <a href={`mailto:${LEGAL_CONTACT_EMAIL}`}>{LEGAL_CONTACT_EMAIL}</a>.
      </p>
    </LegalPage>
  );
};
