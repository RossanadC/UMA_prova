using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace UMA
{
    public class DNAEffector : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler
    {
        public IDNASelector dNAEffector;
        public string dnaName;

        private bool editing = false;

        public void Setup(IDNASelector dNAEffector,
            string dnaName, string label, float value)
        {
            this.dNAEffector = dNAEffector;
            this.dnaName = dnaName;

            Text t = GetComponentInChildren<Text>();
            t.text = label;


            Slider slider = GetComponentInChildren<Slider>();

            if (slider != null)
            {
                DNASliderInteraction interaction =
                    slider.GetComponent<DNASliderInteraction>();

                if (interaction == null)
                {
                    interaction = slider.gameObject
                        .AddComponent<DNASliderInteraction>();
                }

                interaction.effector = this;
            }

            Reset(value);
        }

        public void Reset(float value)
        {
            Slider slider = GetComponentInChildren<Slider>();
            slider.SetValueWithoutNotify(value);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            editing = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            editing = false;

            if (dNAEffector is NewUMAGUI gui)
            {
                gui.EndDNAEdit();
            }
        }

        public void DNAChanged(float value)
        {
            if (dNAEffector is NewUMAGUI gui)
            {
                if (editing)
                {
                    gui.BeginDNAEdit(dnaName);
                }
                else
                {
                    gui.EndDNAEdit();
                    gui.BeginDNAEdit(dnaName);
                }
            }

            dNAEffector.SetDNA(dnaName, value);

            if (!editing && dNAEffector is NewUMAGUI ui)
            {
                ui.EndDNAEdit();
            }
        }
    }
}