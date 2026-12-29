/* Contact form sends messages through Web3Forms using the configured public access key. */
const portfolioContact = { email: 'martineztaija@gmail.com', github: '', linkedin: '', resume: '' };
const WEB3FORMS_ACCESS_KEY = 'c46ca64e-27d0-4370-9427-7fad6ea22a65';

function initContact() {
  const form = document.querySelector('#contact-form');
  if (!form) return;
  const links = document.querySelector('#professional-links');
  const note = document.querySelector('#contact-note');
  const submit = document.querySelector('#contact-submit');
  const status = document.querySelector('#form-status');

  for (const [label, url] of [['GitHub', portfolioContact.github], ['LinkedIn', portfolioContact.linkedin], ['Résumé', portfolioContact.resume]]) {
    if (!url) continue;
    const a = document.createElement('a');
    a.href = url; a.className = 'button secondary'; a.textContent = label;
    if (/^https?:/i.test(url)) { a.target = '_blank'; a.rel = 'noopener noreferrer'; }
    links.appendChild(a);
  }
  note.textContent = 'Send me a message directly through this form. Your email app is not required.';
  submit.textContent = 'Send message';

  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (!form.reportValidity()) return;
    const name = document.querySelector('#sender-name').value.trim();
    const email = document.querySelector('#sender-email').value.trim();
    const subject = document.querySelector('#subject').value.trim();
    const message = document.querySelector('#message').value.trim();
    submit.disabled = true; submit.textContent = 'Sending...';
    status.textContent = 'Sending your message. Please wait...';
    try {
      const response = await fetch('https://api.web3forms.com/submit', {
        method: 'POST', headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
        body: JSON.stringify({ access_key: WEB3FORMS_ACCESS_KEY, name, email, subject, message, from_name: 'Taija Martinez Portfolio', replyto: email })
      });
      const result = await response.json();
      if (!response.ok || result.success !== true) throw new Error(result.message || 'Submission failed');
      status.textContent = 'Message sent successfully. Thank you for contacting me!';
      form.reset();
    } catch (error) {
      status.textContent = 'Message could not be sent right now. Please try again or email martineztaija@gmail.com directly.';
    } finally { submit.disabled = false; submit.textContent = 'Send message'; }
  });
}

document.addEventListener('DOMContentLoaded', initContact);
