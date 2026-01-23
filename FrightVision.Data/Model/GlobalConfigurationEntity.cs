using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrightVision.Data.Model
{
    [Table("GlobalConfiguration")]
    public class GlobalConfigurationEntity : EquatableEntityBase
    {
        /// <summary>
        /// todo: This might duplicate or double as a tenant/installation Id in the future
        /// </summary>
        
        [Key]
        public Guid Id { get; set; }

        public string AttractionId { get; set; } = string.Empty;

        public int ClipGroupingBufferTime { get; set; } = 30;

        public bool ShowEpcInCapureApp { get; set; }
    }
}
