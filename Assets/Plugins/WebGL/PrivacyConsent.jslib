mergeInto(LibraryManager.library, {
  ArrowReplica_ReadPrivacyConsent: function () {
    try { return window.localStorage.getItem('ArrowReplica.privacy_agreed') === '1' ? 1 : 0; }
    catch (error) { return -1; }
  },
  ArrowReplica_SavePrivacyConsent: function () {
    try { window.localStorage.setItem('ArrowReplica.privacy_agreed', '1'); }
    catch (error) { console.warn('Unable to persist privacy consent in localStorage.'); }
  }
});
