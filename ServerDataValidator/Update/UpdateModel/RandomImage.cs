using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerDataValidator.Update.UpdateModel
{
    internal readonly record struct RandomImage
    {
        public string AuthorURL { get; init; }

        public string ImgUrl { get; init; }

        public string Author { get; init; }

        public string Title { get; init; }

        public long AddedByID { get; init; }

        public string AddedByName { get; init; }
    }
}
