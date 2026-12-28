#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DreamMovers.Tests
{
    /// <summary>The dealer's screen with the sandbox's made-up antiques: picking, prices and selling.</summary>
    public class DMMerchantTests
    {
        const string ScenePath = "Assets/_Sandbox/AntiqueShop/AntiqueShop.unity";

        [UnityTest]
        public IEnumerator SellingPaysWhatTheScreenPromised()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var shop = Object.FindFirstObjectByType<DMMerchantSandbox>();
            DMMerchantView view = shop.View;
            VisualElement root = view.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsTrue(view.IsOpen);
            Assert.AreEqual(shop.Items.Count, root.Q<ScrollView>("items").childCount, "a row for each");
            Assert.IsFalse(view.SellSelected(), "nothing picked, nothing sold");

            // A cracked one fetches what is left of its value.
            DMMerchantItem cracked = shop.Items.First(i => i.Cracks > 0);
            Assert.AreEqual(cracked.RemainingValue, shop.PriceOf(cracked));
            Assert.Less(shop.PriceOf(cracked), cracked.FullValue);

            DMMerchantItem other = shop.Items.First(i => i.Id != cracked.Id);
            view.SetSelected(cracked.Id, true);
            view.SetSelected(other.Id, true);
            int promised = shop.PriceOf(cracked) + shop.PriceOf(other);
            Assert.AreEqual(promised, view.SelectedTotal);
            Assert.AreEqual(promised.ToString("N0"), root.Q<Label>("total").text);
            yield return new WaitForSeconds(0.3f);
            int before = shop.Money;
            int count = shop.Items.Count;
            Assert.IsTrue(view.SellSelected());
            Assert.AreEqual(before + promised, shop.Money);
            Assert.AreEqual(count - 2, shop.Items.Count);
            Assert.AreEqual(0, view.SelectedCount, "sold ones are no longer picked");
            Assert.AreEqual(DisplayStyle.None, root.Q("nothing").resolvedStyle.display);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(shop.Money.ToString("N0"), root.Q<Label>("money").text, "the money runs up to it");

            foreach (DMMerchantItem item in shop.Items)
            {
                view.SetSelected(item.Id, true);
            }
            Assert.IsTrue(view.SellSelected());
            yield return null;
            Assert.AreEqual(DisplayStyle.Flex, root.Q("nothing").resolvedStyle.display, "an empty counter says so");

            view.Close();
            Assert.IsFalse(view.IsOpen);
            Assert.IsFalse(DMMotion.IsShown(root));
        }
    }
}
#endif
