using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// GPU time that pays for the new light. Contact shadows cost 0.6 to 1.0 ms here and could not be told apart in
// the pictures, so they are off. -nothrift turns them back on.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void ThriftRig(){ThriftContact(Valley.Off("thrift"));}
        void ThriftContact(bool on){
            if(!GetComponent<Volume>().profile.TryGet<ContactShadows>(out var contact))return;
            contact.enable.Override(on);
            lens.GetComponent<HDAdditionalCameraData>().renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ContactShadows,on);
        }
    }
}
