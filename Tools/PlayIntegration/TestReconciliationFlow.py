"""Pin the SDK routing boundary. Runtime ledger behavior is in IntegrationChecks."""
import unittest
from pathlib import Path

class StoreFlow(unittest.TestCase):
    def test_paid_continue_uses_held_balance_guard(self):
        catalog = Path(__file__).with_name('ProductionCatalog.cs').read_text()
        self.assertEqual(catalog.count('Progress.StoreBalance='), 1)
        self.assertIn('Progress.StoreBalance=()=>wallet.Spendable;', catalog)

    def test_late_notifications_do_not_fulfill(self):
        source = Path(__file__).with_name('PlayCatalog.cs').read_text()
        self.assertIn('store.ProcessPendingOrdersOnPurchasesFetched(false)', source)
        self.assertIn('store.OnPurchasePending+=RefreshNotifiedOrder;', source)
        notice = source.split('void RefreshNotifiedOrder(',1)[1].split('int recoveryEpoch;',1)[0]
        self.assertIn('store.FetchPurchases()', notice)
        for bad in ('wallet.Write(', 'Pending(order)', 'ConfirmPurchase('):
            self.assertNotIn(bad, notice)
        self.assertEqual(source.count('Pending(order);'),1)
        fetched = source.split('bool returned=VisitOwned(orders,',1)[1].split('notifications.Clear()',1)[0]
        self.assertIn('Pending(order);', fetched)
        self.assertIn('order unavailable', fetched)
        self.assertLess(source.index('wallet.Write('),source.index('store.ConfirmPurchase('))

    def test_review_without_ad_initialization(self):
        source = Path(__file__).with_name('GuestAds.java').read_text()
        review = source.split('private static void refreshPrivacy',1)[1].split('private static boolean defer',1)[0]
        self.assertNotIn('MobileAds.initialize',review)
        self.assertIn('if (!interactive)',review)
        self.assertLess(review.index('ConsentStatus.REQUIRED'),review.index('loadAndShowConsentFormIfRequired'))
        self.assertLess(review.index('PrivacyOptionsRequirementStatus.NOT_REQUIRED'),review.index('review="none"'))
        self.assertIn('if (epoch!=consentEpoch) return;',review)
        self.assertNotIn('consent.reset(',source)
        blocked = source.split('private static void blocked()',1)[1].split('}',1)[0]
        self.assertIn('updated=false;',blocked)
        self.assertEqual(source.count('updated=error==null && settled();'),2)
        self.assertIn('if (error!=null || !settled())',review)
        self.assertNotIn('ConsentDebugSettings',source)

    def test_cancel_before_decoder_allocation(self):
        source = Path(__file__).with_name('PlayBridge.cs').read_text()
        video = source.split('IEnumerator LoadVideo(',1)[1].split('void CancelRequest',1)[0]
        release = video.index('yield return Resources.UnloadUnusedAssets()')
        self.assertLess(video.index('VillageArt.ReleaseSceneArt();'), release)
        request = video.index('AdCall("video",id)')
        for guard in ('request!=id','!status','!ReferenceEquals(profile,Progress.Current)'):
            self.assertTrue(release < video.index(guard) < request)
        self.assertEqual(source.count('AdCall("video",id)'),1)
